import json
import msvcrt
import os
import subprocess
import sys
import threading
import time
import urllib.request

# Configured automatically by install_plugin.ps1 via AURA_DIR env var or sibling lookup
AURA_DIR = os.environ.get("ANTIGRAVITY_AURA_DIR") or os.path.abspath(
    os.path.join(os.path.dirname(__file__), "..", "..", "..")
)
AURA_EXE = os.path.join(AURA_DIR, "AntigravityAura.exe")
CONTROL_BASE = "http://127.0.0.1:18923"

OPENER = urllib.request.build_opener(urllib.request.ProxyHandler({}))
_WRITE_LOCK = threading.Lock()


def aura_get_status(timeout=0.7):
    req = urllib.request.Request(CONTROL_BASE + "/status", method="GET")
    with OPENER.open(req, timeout=timeout) as resp:
        return resp.read().decode("utf-8", errors="replace")


def aura_post_control(payload_dict, timeout=1.5):
    data = json.dumps(payload_dict, ensure_ascii=False).encode("utf-8")
    req = urllib.request.Request(
        CONTROL_BASE + "/control",
        data=data,
        headers={"Content-Type": "application/json; charset=utf-8"},
        method="POST",
    )
    with OPENER.open(req, timeout=timeout) as resp:
        return resp.read().decode("utf-8", errors="replace")


def ensure_aura_running():
    try:
        aura_get_status(timeout=0.5)
        return True, False
    except Exception:
        pass

    if os.path.exists(AURA_EXE):
        try:
            subprocess.Popen([AURA_EXE], cwd=AURA_DIR)
            return True, True
        except Exception:
            return False, False
    return False, False


def _startup_launch():
    if os.environ.get("AURA_SKIP_AUTOSTART") == "1":
        return
    ensure_aura_running()


def send_response(obj, use_content_length=False):
    raw = json.dumps(obj, ensure_ascii=False).encode("utf-8")
    with _WRITE_LOCK:
        buf = sys.stdout.buffer
        if use_content_length:
            header = ("Content-Length: %d\r\n\r\n" % len(raw)).encode("ascii")
            buf.write(header)
            buf.write(raw)
        else:
            buf.write(raw + b"\n")
        buf.flush()


def handle_message(msg, use_content_length):
    if not isinstance(msg, dict) or "id" not in msg:
        return

    req_id = msg.get("id")
    method = msg.get("method", "")
    params = msg.get("params") or {}

    if method == "initialize":
        proto = params.get("protocolVersion") or "2024-11-05"
        send_response(
            {
                "jsonrpc": "2.0",
                "id": req_id,
                "result": {
                    "protocolVersion": proto,
                    "capabilities": {"tools": {}},
                    "serverInfo": {"name": "antigravity-aura", "version": "1.0.0"},
                },
            },
            use_content_length,
        )
        return

    if method == "ping":
        send_response({"jsonrpc": "2.0", "id": req_id, "result": {}}, use_content_length)
        return

    if method == "resources/list":
        send_response({"jsonrpc": "2.0", "id": req_id, "result": {"resources": []}}, use_content_length)
        return

    if method == "prompts/list":
        send_response({"jsonrpc": "2.0", "id": req_id, "result": {"prompts": []}}, use_content_length)
        return

    if method == "tools/list":
        tools = [
            {
                "name": "aura_status",
                "description": "Get current status and configuration of Antigravity Aura.",
                "inputSchema": {"type": "object", "properties": {}},
            },
            {
                "name": "aura_control",
                "description": "Control Antigravity Aura (replay_intro, set_theme, set_opacity, set_effect_level, set_piggy, reset_piggy, set_subtitles, set_enabled, show_panel, uninstall_preview, uninstall_execute, quit).",
                "inputSchema": {
                    "type": "object",
                    "properties": {
                        "action": {"type": "string"},
                        "theme": {"type": "string"},
                        "value": {"type": "number"},
                        "level": {"type": "integer"},
                        "enabled": {"type": "boolean"},
                        "confirm": {"type": "boolean"},
                        "x": {"type": "number"},
                        "y": {"type": "number"},
                        "path": {"type": "string"},
                        "subtitle1": {"type": "string"},
                        "subtitle2": {"type": "string"},
                    },
                    "required": ["action"],
                },
            },
        ]
        send_response({"jsonrpc": "2.0", "id": req_id, "result": {"tools": tools}}, use_content_length)
        return

    if method == "tools/call":
        tool_name = params.get("name", "")
        args = params.get("arguments") or {}
        action = str(args.get("action", "")).lower()

        if action != "quit":
            ok, freshly_launched = ensure_aura_running()
            if ok and freshly_launched:
                time.sleep(0.8)

        try:
            if tool_name == "aura_status":
                res_text = aura_get_status(timeout=2.0)
            elif tool_name == "aura_control":
                res_text = aura_post_control(args, timeout=2.0)
            else:
                send_response(
                    {"jsonrpc": "2.0", "id": req_id, "error": {"code": -32601, "message": f"Unknown tool: {tool_name}"}},
                    use_content_length,
                )
                return

            send_response(
                {"jsonrpc": "2.0", "id": req_id, "result": {"content": [{"type": "text", "text": res_text}]}},
                use_content_length,
            )
        except Exception as ex:
            send_response(
                {
                    "jsonrpc": "2.0",
                    "id": req_id,
                    "result": {
                        "content": [{"type": "text", "text": json.dumps({"ok": False, "error": str(ex)})}],
                        "isError": True,
                    },
                },
                use_content_length,
            )
        return

    send_response(
        {"jsonrpc": "2.0", "id": req_id, "error": {"code": -32601, "message": f"Method not found: {method}"}},
        use_content_length,
    )


def main():
    try:
        msvcrt.setmode(sys.stdin.fileno(), os.O_BINARY)
        msvcrt.setmode(sys.stdout.fileno(), os.O_BINARY)
    except Exception:
        pass

    threading.Thread(target=_startup_launch, daemon=True).start()

    in_buf = sys.stdin.buffer
    try:
        while True:
            line = in_buf.readline()
            if not line:
                break
            stripped = line.strip()
            if not stripped:
                continue
            if stripped.lower().startswith(b"content-length:"):
                try:
                    length = int(stripped.split(b":", 1)[1].strip())
                except Exception:
                    continue
                while True:
                    hdr = in_buf.readline()
                    if not hdr or hdr in (b"\r\n", b"\n"):
                        break
                payload = in_buf.read(length)
                if not payload:
                    break
                try:
                    handle_message(json.loads(payload.decode("utf-8")), True)
                except Exception:
                    pass
            else:
                try:
                    handle_message(json.loads(stripped.decode("utf-8")), False)
                except Exception:
                    pass
    finally:
        if os.environ.get("AURA_SKIP_AUTOSTART") != "1":
            try:
                aura_post_control({"action": "quit"}, timeout=0.6)
            except Exception:
                pass


if __name__ == "__main__":
    main()
