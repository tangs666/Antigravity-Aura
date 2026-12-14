using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.WebSockets;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace AntigravityAura
{
    [DataContract]
    internal class CdpTargetInfo
    {
        [DataMember(Name = "id")] public string Id { get; set; }
        [DataMember(Name = "type")] public string Type { get; set; }
        [DataMember(Name = "title")] public string Title { get; set; }
        [DataMember(Name = "webSocketDebuggerUrl")] public string WebSocketDebuggerUrl { get; set; }
    }

    public class CdpTranslator : IDisposable
    {
        private readonly AuraConfig _config;
        private readonly HashSet<string> _injectedTargets = new HashSet<string>();
        private readonly object _lock = new object();
        private Thread _worker;
        private volatile bool _running = false;
        private volatile bool _connected = false;
        private volatile bool _lastEnabledState = false;

        public bool IsConnected { get { return _connected; } }

        public CdpTranslator(AuraConfig config)
        {
            _config = config;
            _lastEnabledState = config.ChineseUiEnabled;
        }

        public void Start()
        {
            if (_running) return;
            _running = true;
            _worker = new Thread(PollLoop) { IsBackground = true, Name = "CdpTranslator" };
            _worker.Start();
        }

        public void NotifyConfigChanged()
        {
            bool enabled = _config.ChineseUiEnabled;
            if (!enabled && _lastEnabledState)
            {
                ThreadPool.QueueUserWorkItem(_ => RestoreAllTargets());
            }
            else if (enabled && !_lastEnabledState)
            {
                lock (_lock) { _injectedTargets.Clear(); }
            }
            _lastEnabledState = enabled;
        }

        public void Stop()
        {
            _running = false;
            _connected = false;
        }

        public void Dispose()
        {
            Stop();
        }

        private void PollLoop()
        {
            while (_running)
            {
                try
                {
                    if (_config.ChineseUiEnabled)
                    {
                        var targets = FetchPageTargets(_config.CdpPort);
                        if (targets != null && targets.Count > 0)
                        {
                            _connected = true;
                            string script = BuildTranslationScript();
                            foreach (var t in targets)
                            {
                                if (string.IsNullOrEmpty(t.Id) || string.IsNullOrEmpty(t.WebSocketDebuggerUrl)) continue;
                                bool needsInject;
                                lock (_lock) { needsInject = !_injectedTargets.Contains(t.Id); }
                                if (needsInject)
                                {
                                    if (InjectIntoTarget(t.WebSocketDebuggerUrl, script))
                                    {
                                        lock (_lock) { _injectedTargets.Add(t.Id); }
                                    }
                                }
                            }
                        }
                        else
                        {
                            _connected = false;
                            lock (_lock) { _injectedTargets.Clear(); }
                        }
                    }
                    else
                    {
                        var targets = FetchPageTargets(_config.CdpPort);
                        _connected = (targets != null && targets.Count > 0);
                    }
                }
                catch
                {
                    _connected = false;
                }

                for (int i = 0; i < 20 && _running; i++) Thread.Sleep(100);
            }
        }

        private void RestoreAllTargets()
        {
            try
            {
                var targets = FetchPageTargets(_config.CdpPort);
                if (targets == null) return;
                string restoreJs = "if (window.__agAuraZhRestore) window.__agAuraZhRestore();";
                foreach (var t in targets)
                {
                    if (!string.IsNullOrEmpty(t.WebSocketDebuggerUrl))
                    {
                        EvaluateOnly(t.WebSocketDebuggerUrl, restoreJs);
                    }
                }
                lock (_lock) { _injectedTargets.Clear(); }
            }
            catch { }
        }

        private static List<CdpTargetInfo> FetchPageTargets(int port)
        {
            try
            {
                var req = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:" + port + "/json/list");
                req.Method = "GET";
                req.Timeout = 1000;
                req.ReadWriteTimeout = 1000;
                req.Proxy = null;

                using (var resp = (HttpWebResponse)req.GetResponse())
                using (var stream = resp.GetResponseStream())
                {
                    if (stream == null) return null;
                    var ser = new DataContractJsonSerializer(typeof(List<CdpTargetInfo>));
                    var all = ser.ReadObject(stream) as List<CdpTargetInfo>;
                    if (all == null) return null;

                    var pages = new List<CdpTargetInfo>();
                    foreach (var item in all)
                    {
                        if (item != null &&
                            string.Equals(item.Type, "page", StringComparison.OrdinalIgnoreCase) &&
                            !string.IsNullOrEmpty(item.WebSocketDebuggerUrl))
                        {
                            pages.Add(item);
                        }
                    }
                    return pages;
                }
            }
            catch
            {
                return null;
            }
        }

        private static bool InjectIntoTarget(string wsUrl, string jsSource)
        {
            try { return InjectIntoTargetAsync(wsUrl, jsSource).GetAwaiter().GetResult(); }
            catch { return false; }
        }

        private static void EvaluateOnly(string wsUrl, string jsExpr)
        {
            try { EvaluateOnlyAsync(wsUrl, jsExpr).GetAwaiter().GetResult(); }
            catch { }
        }

        private static async Task<bool> InjectIntoTargetAsync(string wsUrl, string jsSource)
        {
            using (var ws = new ClientWebSocket())
            using (var cts = new CancellationTokenSource(3000))
            {
                await ws.ConnectAsync(new Uri(wsUrl), cts.Token);
                string escaped = JsonEscape(jsSource);

                await SendTextAsync(ws, "{\"id\":1,\"method\":\"Page.enable\"}", cts.Token);
                await SendTextAsync(ws, "{\"id\":2,\"method\":\"Page.addScriptToEvaluateOnNewDocument\",\"params\":{\"source\":" + escaped + "}}", cts.Token);
                await SendTextAsync(ws, "{\"id\":3,\"method\":\"Runtime.evaluate\",\"params\":{\"expression\":" + escaped + ",\"returnByValue\":false}}", cts.Token);

                byte[] buf = new byte[4096];
                try
                {
                    using (var drainCts = new CancellationTokenSource(250))
                    {
                        await ws.ReceiveAsync(new ArraySegment<byte>(buf), drainCts.Token);
                    }
                }
                catch { }

                try { await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "done", CancellationToken.None); }
                catch { }
                return true;
            }
        }

        private static async Task EvaluateOnlyAsync(string wsUrl, string jsExpr)
        {
            using (var ws = new ClientWebSocket())
            using (var cts = new CancellationTokenSource(2000))
            {
                await ws.ConnectAsync(new Uri(wsUrl), cts.Token);
                string escaped = JsonEscape(jsExpr);
                await SendTextAsync(ws, "{\"id\":1,\"method\":\"Runtime.evaluate\",\"params\":{\"expression\":" + escaped + ",\"returnByValue\":false}}", cts.Token);
                try { await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "done", CancellationToken.None); } catch { }
            }
        }

        private static async Task SendTextAsync(ClientWebSocket ws, string text, CancellationToken ct)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(text);
            await ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, ct);
        }

        private static string LoadDictionaryJson()
        {
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "dict_zh.json");
            if (File.Exists(path))
            {
                try
                {
                    string raw = File.ReadAllText(path, Encoding.UTF8).Trim();
                    if (raw.StartsWith("{")) return raw;
                }
                catch { }
            }
            return "{\"exact\":{\"New Conversation\":\"新建对话\",\"Automations\":\"自动化任务\",\"Customization\":\"自定义扩展\",\"Settings\":\"设置\"},\"patterns\":[]}";
        }

        private static string BuildTranslationScript()
        {
            string dictJson = LoadDictionaryJson();
            var sb = new StringBuilder();
            sb.Append("(function(){\n");
            sb.Append("  const DICT = ").Append(dictJson).Append(";\n");
            sb.Append("  const EXACT = DICT.exact || {};\n");
            sb.Append("  const PATTERNS = (DICT.patterns || []).map(p => ({ re: new RegExp(p.regex), rep: p.replace }));\n");
            sb.Append("  if (window.__agAuraZhRestore) window.__agAuraZhRestore();\n");
            sb.Append("  const origText = new Map();\n");
            sb.Append("  const origAttr = new Map();\n");
            sb.Append("  const activeRafs = new Set();\n");
            sb.Append("  const SKIP_TAGS = new Set(['SCRIPT','STYLE','CODE','PRE','TEXTAREA','INPUT','SVG','PATH','NOSCRIPT','CANVAS']);\n");

            sb.Append("  const styleEl = document.createElement('style');\n");
            sb.Append("  styleEl.id = 'ag-aura-prism-style';\n");
            sb.Append("  styleEl.textContent = `\n");
            sb.Append("    .ag-aura-tier-low { color: #38BDF8 !important; font-weight: 600 !important; }\n");
            sb.Append("    .ag-aura-tier-medium { color: #C084FC !important; font-weight: 600 !important; }\n");
            sb.Append("    .ag-aura-tier-high { color: #FB923C !important; font-weight: 600 !important; }\n");
            sb.Append("    .ag-aura-tier-extra { color: #F87171 !important; font-weight: 600 !important; text-shadow: 0 0 10px rgba(248,113,113,0.42); }\n");
            sb.Append("    .ag-aura-hidden-native { position: absolute !important; width: 1px !important; height: 1px !important; opacity: 0 !important; pointer-events: none !important; overflow: hidden !important; margin: 0 !important; padding: 0 !important; }\n");
            sb.Append("    .ag-aura-effort-card { padding: 10px 12px; margin: 6px 8px; border-radius: 11px; background: rgba(28, 12, 20, 0.84); border: 1px solid rgba(239, 68, 68, 0.48); box-shadow: 0 0 18px rgba(239,68,68,0.16); transition: border-color 0.25s, box-shadow 0.25s, background 0.25s; }\n");
            sb.Append("    .ag-aura-effort-hdr { display: flex; align-items: center; justify-content: space-between; margin-bottom: 8px; font-size: 12px; line-height: 1.25; }\n");
            sb.Append("    .ag-aura-effort-title { color: #F1F5F9; font-weight: 500; }\n");
            sb.Append("    .ag-aura-effort-badge { font-size: 12.5px; font-weight: 700; transition: color 0.2s; }\n");
            sb.Append("    .ag-aura-effort-track { position: relative; height: 26px; border-radius: 999px; background: rgba(18, 18, 28, 0.96); border: 1px solid rgba(255,255,255,0.14); overflow: hidden; cursor: grab; user-select: none; -webkit-user-select: none; touch-action: none; pointer-events: auto; }\n");
            sb.Append("    .ag-aura-effort-track.is-dragging { cursor: grabbing; }\n");
            sb.Append("    .ag-aura-effort-fill { position: absolute; left: 0; top: 0; bottom: 0; border-radius: 999px; transition: width 0.12s ease-out, background 0.2s; pointer-events: none; }\n");
            sb.Append("    .ag-aura-effort-canvas { position: absolute; left: 0; top: 0; width: 100%; height: 100%; pointer-events: none; }\n");
            sb.Append("    .ag-aura-effort-thumb { position: absolute; top: 2px; width: 22px; height: 22px; border-radius: 50%; background: #FFFFFF; box-shadow: 0 0 14px rgba(255,255,255,0.96); pointer-events: none; transition: left 0.12s ease-out, transform 0.1s; }\n");
            sb.Append("    .ag-aura-effort-track.is-dragging .ag-aura-effort-fill, .ag-aura-effort-track.is-dragging .ag-aura-effort-thumb { transition: none !important; }\n");
            sb.Append("    .ag-aura-effort-track.is-dragging .ag-aura-effort-thumb { transform: scale(1.08); box-shadow: 0 0 20px rgba(255,255,255,1); }\n");
            sb.Append("  `;\n");
            sb.Append("  (document.head || document.documentElement).appendChild(styleEl);\n");

            sb.Append("  function isExcluded(el) {\n");
            sb.Append("    let cur = el;\n");
            sb.Append("    while (cur && cur.nodeType === 1) {\n");
            sb.Append("      if (SKIP_TAGS.has(cur.tagName)) return true;\n");
            sb.Append("      if (cur.isContentEditable) return true;\n");
            sb.Append("      const cls = cur.className;\n");
            sb.Append("      if (typeof cls === 'string' && (cls.includes('monaco-editor') || cls.includes('view-lines') || cls.includes('prose') || cls.includes('markdown') || cls.includes('ag-aura-effort-card'))) return true;\n");
            sb.Append("      if (cur.getAttribute && cur.getAttribute('role') === 'textbox') return true;\n");
            sb.Append("      cur = cur.parentElement;\n");
            sb.Append("    }\n");
            sb.Append("    return false;\n");
            sb.Append("  }\n");

            sb.Append("  function translateStr(s) {\n");
            sb.Append("    if (!s || s.length > 280) return null;\n");
            sb.Append("    const trimmed = s.trim();\n");
            sb.Append("    if (!trimmed) return null;\n");
            sb.Append("    const norm = trimmed.replace(/\\s+/g, ' ');\n");
            sb.Append("    const lead = (s.match(/^\\s*/) || [''])[0];\n");
            sb.Append("    const trail = (s.match(/\\s*$/) || [''])[0];\n");
            sb.Append("    if (Object.prototype.hasOwnProperty.call(EXACT, trimmed)) return lead + EXACT[trimmed] + trail;\n");
            sb.Append("    if (Object.prototype.hasOwnProperty.call(EXACT, norm)) return lead + EXACT[norm] + trail;\n");
            sb.Append("    for (let i = 0; i < PATTERNS.length; i++) {\n");
            sb.Append("      if (PATTERNS[i].re.test(norm)) {\n");
            sb.Append("        return lead + norm.replace(PATTERNS[i].re, PATTERNS[i].rep) + trail;\n");
            sb.Append("      }\n");
            sb.Append("    }\n");
            sb.Append("    return null;\n");
            sb.Append("  }\n");

            sb.Append("  function translateAttr(el, attrName) {\n");
            sb.Append("    if (!el.hasAttribute || !el.hasAttribute(attrName)) return;\n");
            sb.Append("    const val = el.getAttribute(attrName);\n");
            sb.Append("    const tr = translateStr(val);\n");
            sb.Append("    if (tr !== null && tr !== val) {\n");
            sb.Append("      let rec = origAttr.get(el);\n");
            sb.Append("      if (!rec) { rec = {}; origAttr.set(el, rec); }\n");
            sb.Append("      if (!(attrName in rec)) rec[attrName] = val;\n");
            sb.Append("      el.setAttribute(attrName, tr);\n");
            sb.Append("    }\n");
            sb.Append("  }\n");

            sb.Append("  const TIER_RE = /^(Low|Medium|High|Extra High|Extra)$/i;\n");
            sb.Append("  const MODEL_CTX_RE = /(Gemini|Claude|Orchestrator|GPT)/i;\n");
            sb.Append("  function styleTierElement(el) {\n");
            sb.Append("    if (!el || el.nodeType !== 1 || el.closest('.ag-aura-effort-card')) return;\n");
            sb.Append("    const txt = (el.textContent || '').trim();\n");
            sb.Append("    if (!TIER_RE.test(txt) || el.children.length > 0) return;\n");
            sb.Append("    const row = el.closest('button, [role=\"menuitem\"], [role=\"option\"], [role=\"listitem\"], li, div');\n");
            sb.Append("    const ctxTxt = row ? (row.textContent || '') : '';\n");
            sb.Append("    if (!MODEL_CTX_RE.test(ctxTxt)) return;\n");
            sb.Append("    el.classList.remove('ag-aura-tier-low','ag-aura-tier-medium','ag-aura-tier-high','ag-aura-tier-extra');\n");
            sb.Append("    const low = txt.toLowerCase();\n");
            sb.Append("    if (low === 'low') el.classList.add('ag-aura-tier-low');\n");
            sb.Append("    else if (low === 'medium') el.classList.add('ag-aura-tier-medium');\n");
            sb.Append("    else if (low === 'high') el.classList.add('ag-aura-tier-high');\n");
            sb.Append("    else el.classList.add('ag-aura-tier-extra');\n");
            sb.Append("  }\n");

            sb.Append("  const TIER_THEMES = {\n");
            sb.Append("    low:    { label: 'Low',    grad: 'linear-gradient(90deg,#0c4a6e,#0284c7 62%,#bae6fd)', border: 'rgba(56,189,248,0.52)',  bg: 'rgba(12,24,38,0.84)', color: '#38BDF8', shadow: '0 0 16px rgba(56,189,248,0.18)' },\n");
            sb.Append("    medium: { label: 'Medium', grad: 'linear-gradient(90deg,#4c1d95,#9333ea 62%,#e9d5ff)', border: 'rgba(192,132,252,0.52)', bg: 'rgba(24,14,38,0.84)', color: '#C084FC', shadow: '0 0 16px rgba(192,132,252,0.18)' },\n");
            sb.Append("    high:   { label: 'High',   grad: 'linear-gradient(90deg,#7c2d12,#ea580c 62%,#fed7aa)', border: 'rgba(251,146,60,0.52)',  bg: 'rgba(36,18,12,0.84)', color: '#FB923C', shadow: '0 0 16px rgba(251,146,60,0.18)' },\n");
            sb.Append("    extra:  { label: 'Extra',  grad: 'linear-gradient(90deg,#7f1d1d,#ef4444 62%,#fecaca)', border: 'rgba(239,68,68,0.56)',   bg: 'rgba(34,11,16,0.86)', color: '#F87171', shadow: '0 0 18px rgba(239,68,68,0.22)' }\n");
            sb.Append("  };\n");
            sb.Append("  function pickTierTheme(label, frac) {\n");
            sb.Append("    const l = (label || '').toLowerCase();\n");
            sb.Append("    if (l.includes('extra') || l.includes('max')) return TIER_THEMES.extra;\n");
            sb.Append("    if (l.includes('high')) return TIER_THEMES.high;\n");
            sb.Append("    if (l.includes('med')) return TIER_THEMES.medium;\n");
            sb.Append("    if (l.includes('low') || l.includes('min') || l.includes('none')) return TIER_THEMES.low;\n");
            sb.Append("    if (frac >= 0.85) return TIER_THEMES.extra;\n");
            sb.Append("    if (frac >= 0.55) return TIER_THEMES.high;\n");
            sb.Append("    if (frac >= 0.25) return TIER_THEMES.medium;\n");
            sb.Append("    return TIER_THEMES.low;\n");
            sb.Append("  }\n");

            sb.Append("  function createEffortCard(count, initIdx, labels, onSelect) {\n");
            sb.Append("    const card = document.createElement('div');\n");
            sb.Append("    card.className = 'ag-aura-effort-card';\n");
            sb.Append("    card.addEventListener('pointerdown', e => e.stopPropagation());\n");
            sb.Append("    card.addEventListener('mousedown', e => e.stopPropagation());\n");
            sb.Append("    card.addEventListener('click', e => e.stopPropagation());\n");
            sb.Append("    const hdr = document.createElement('div'); hdr.className = 'ag-aura-effort-hdr';\n");
            sb.Append("    const ttl = document.createElement('span'); ttl.className = 'ag-aura-effort-title'; ttl.textContent = '推理等级';\n");
            sb.Append("    const badge = document.createElement('span'); badge.className = 'ag-aura-effort-badge';\n");
            sb.Append("    hdr.appendChild(ttl); hdr.appendChild(badge);\n");
            sb.Append("    const track = document.createElement('div'); track.className = 'ag-aura-effort-track';\n");
            sb.Append("    const fill = document.createElement('div'); fill.className = 'ag-aura-effort-fill';\n");
            sb.Append("    const cvs = document.createElement('canvas'); cvs.className = 'ag-aura-effort-canvas';\n");
            sb.Append("    const thumb = document.createElement('div'); thumb.className = 'ag-aura-effort-thumb';\n");
            sb.Append("    track.appendChild(fill); track.appendChild(cvs); track.appendChild(thumb);\n");
            sb.Append("    card.appendChild(hdr); card.appendChild(track);\n");

            sb.Append("    let curIdx = Math.max(0, Math.min(count - 1, initIdx));\n");
            sb.Append("    let fillFrac = count > 1 ? curIdx / (count - 1) : 1;\n");
            sb.Append("    function renderAtFrac(frac, snapIdx) {\n");
            sb.Append("      const clampedFrac = Math.max(0, Math.min(1, frac));\n");
            sb.Append("      curIdx = Math.max(0, Math.min(count - 1, snapIdx));\n");
            sb.Append("      fillFrac = clampedFrac;\n");
            sb.Append("      const lbl = labels[curIdx] || '';\n");
            sb.Append("      const th = pickTierTheme(lbl, clampedFrac);\n");
            sb.Append("      badge.textContent = lbl || th.label;\n");
            sb.Append("      badge.style.color = th.color;\n");
            sb.Append("      card.style.borderColor = th.border;\n");
            sb.Append("      card.style.background = th.bg;\n");
            sb.Append("      card.style.boxShadow = th.shadow;\n");
            sb.Append("      fill.style.background = th.grad;\n");
            sb.Append("      const w = track.clientWidth || 236;\n");
            sb.Append("      const thumbX = 2 + clampedFrac * Math.max(0, w - 26);\n");
            sb.Append("      thumb.style.left = thumbX + 'px';\n");
            sb.Append("      fill.style.width = Math.min(w, thumbX + 24) + 'px';\n");
            sb.Append("    }\n");
            sb.Append("    function renderVisual(idx) {\n");
            sb.Append("      const clampedIdx = Math.max(0, Math.min(count - 1, idx));\n");
            sb.Append("      const frac = count > 1 ? clampedIdx / (count - 1) : 1;\n");
            sb.Append("      renderAtFrac(frac, clampedIdx);\n");
            sb.Append("    }\n");

            sb.Append("    const stars = Array.from({length: 22}, () => ({ x: Math.random(), y: 0.16 + Math.random()*0.68, r: 0.75 + Math.random()*1.5, sp: 0.06 + Math.random()*0.14, ph: Math.random()*6.28 }));\n");
            sb.Append("    let rafId = 0; let lastT = performance.now();\n");
            sb.Append("    function tick(now) {\n");
            sb.Append("      if (!card.isConnected) { activeRafs.delete(rafId); return; }\n");
            sb.Append("      const dt = Math.min(0.05, (now - lastT) / 1000); lastT = now;\n");
            sb.Append("      const w = track.clientWidth || 236; const h = 26;\n");
            sb.Append("      if (cvs.width !== w) { cvs.width = w; cvs.height = h; }\n");
            sb.Append("      const ctx = cvs.getContext('2d');\n");
            sb.Append("      if (ctx) {\n");
            sb.Append("        ctx.clearRect(0, 0, w, h);\n");
            sb.Append("        const maxW = parseFloat(fill.style.width) || (w * Math.max(0.15, fillFrac));\n");
            sb.Append("        for (const st of stars) {\n");
            sb.Append("          st.x = (st.x + st.sp * dt) % 1.0;\n");
            sb.Append("          const px = st.x * maxW; const py = st.y * h;\n");
            sb.Append("          const a = 0.38 + 0.62 * Math.abs(Math.sin(now * 0.0032 + st.ph));\n");
            sb.Append("          ctx.fillStyle = 'rgba(255,255,255,' + a.toFixed(2) + ')';\n");
            sb.Append("          ctx.beginPath(); ctx.arc(px, py, st.r, 0, 6.283); ctx.fill();\n");
            sb.Append("        }\n");
            sb.Append("      }\n");
            sb.Append("      rafId = requestAnimationFrame(tick);\n");
            sb.Append("      activeRafs.add(rafId);\n");
            sb.Append("    }\n");
            sb.Append("    requestAnimationFrame(() => { renderVisual(curIdx); rafId = requestAnimationFrame(tick); activeRafs.add(rafId); });\n");

            sb.Append("    let dragging = false;\n");
            sb.Append("    let lastFiredIdx = curIdx;\n");
            sb.Append("    function updateFromClientX(clientX, isRelease) {\n");
            sb.Append("      const rect = track.getBoundingClientRect();\n");
            sb.Append("      if (rect.width <= 0) return;\n");
            sb.Append("      const frac = Math.max(0, Math.min(1, (clientX - rect.left - 13) / Math.max(1, rect.width - 26)));\n");
            sb.Append("      const idx = count > 1 ? Math.round(frac * (count - 1)) : 0;\n");
            sb.Append("      if (isRelease) {\n");
            sb.Append("        renderVisual(idx);\n");
            sb.Append("        if (idx !== lastFiredIdx) { lastFiredIdx = idx; onSelect(idx); }\n");
            sb.Append("      } else {\n");
            sb.Append("        renderAtFrac(frac, idx);\n");
            sb.Append("      }\n");
            sb.Append("    }\n");
            sb.Append("    function onWinMove(ev) {\n");
            sb.Append("      if (!dragging) return;\n");
            sb.Append("      ev.preventDefault();\n");
            sb.Append("      updateFromClientX(ev.clientX, false);\n");
            sb.Append("    }\n");
            sb.Append("    function onWinUp(ev) {\n");
            sb.Append("      if (!dragging) return;\n");
            sb.Append("      dragging = false;\n");
            sb.Append("      track.classList.remove('is-dragging');\n");
            sb.Append("      window.removeEventListener('pointermove', onWinMove, true);\n");
            sb.Append("      window.removeEventListener('mousemove', onWinMove, true);\n");
            sb.Append("      window.removeEventListener('pointerup', onWinUp, true);\n");
            sb.Append("      window.removeEventListener('mouseup', onWinUp, true);\n");
            sb.Append("      updateFromClientX(ev.clientX, true);\n");
            sb.Append("    }\n");
            sb.Append("    function startDrag(ev) {\n");
            sb.Append("      if (ev.button !== undefined && ev.button !== 0) return;\n");
            sb.Append("      ev.preventDefault();\n");
            sb.Append("      ev.stopPropagation();\n");
            sb.Append("      if (dragging) return;\n");
            sb.Append("      dragging = true;\n");
            sb.Append("      track.classList.add('is-dragging');\n");
            sb.Append("      updateFromClientX(ev.clientX, false);\n");
            sb.Append("      window.addEventListener('pointermove', onWinMove, true);\n");
            sb.Append("      window.addEventListener('mousemove', onWinMove, true);\n");
            sb.Append("      window.addEventListener('pointerup', onWinUp, true);\n");
            sb.Append("      window.addEventListener('mouseup', onWinUp, true);\n");
            sb.Append("    }\n");
            sb.Append("    track.addEventListener('pointerdown', startDrag);\n");
            sb.Append("    track.addEventListener('mousedown', startDrag);\n");
            sb.Append("    badge.style.cursor = 'pointer';\n");
            sb.Append("    badge.addEventListener('click', ev => { ev.preventDefault(); ev.stopPropagation(); const nxt = (curIdx + 1) % count; renderVisual(nxt); lastFiredIdx = nxt; onSelect(nxt); });\n");
            sb.Append("    card.__setIndex = renderVisual;\n");
            sb.Append("    return card;\n");
            sb.Append("  }\n");

            // Universal Model Popup Finder (works even on plain React portal divs without role='menu')
            sb.Append("  const ANCHOR_TXT_RE = /^(View usage|查看用量|Upgrade to AI Ultra|升级至 AI Ultra|Google AI Pro)$/i;\n");
            sb.Append("  const EFFORT_BTN_RE = /^(None|Minimal|Low|Medium|High|Extra High|Extra|Max|低|中|高|极高)$/i;\n");
            sb.Append("  const MODEL_NAME_RE = /^(Gemini\\s+[\\d.]+\\s+\\w+|Claude\\s+\\w+\\s+[\\d.]+|Orchestrator)\\b/i;\n");

            sb.Append("  function findModelPopups() {\n");
            sb.Append("    const candidates = new Set();\n");
            sb.Append("    document.querySelectorAll('[role=\"menu\"], [role=\"listbox\"], [role=\"dialog\"], [data-radix-popper-content-wrapper], [data-state=\"open\"]').forEach(el => candidates.add(el));\n");
            sb.Append("    const walker = document.createTreeWalker(document.body, NodeFilter.SHOW_TEXT, null);\n");
            sb.Append("    let tn;\n");
            sb.Append("    while ((tn = walker.nextNode())) {\n");
            sb.Append("      const tt = (tn.nodeValue || '').trim();\n");
            sb.Append("      if (!ANCHOR_TXT_RE.test(tt)) continue;\n");
            sb.Append("      let cur = tn.parentElement;\n");
            sb.Append("      for (let d = 0; d < 10 && cur && cur !== document.body; d++) {\n");
            sb.Append("        const r = cur.getBoundingClientRect();\n");
            sb.Append("        const txt = cur.textContent || '';\n");
            sb.Append("        if (r.width >= 200 && r.width <= 540 && r.height >= 140 && r.height <= 820 && !cur.querySelector('textarea, [role=\"textbox\"]')) {\n");
            sb.Append("          const matches = txt.match(/(Gemini|Claude|Orchestrator)/gi);\n");
            sb.Append("          if (matches && matches.length >= 2) { candidates.add(cur); break; }\n");
            sb.Append("        }\n");
            sb.Append("        cur = cur.parentElement;\n");
            sb.Append("      }\n");
            sb.Append("    }\n");
            sb.Append("    const valid = [];\n");
            sb.Append("    for (const el of candidates) {\n");
            sb.Append("      if (!el || !el.isConnected) continue;\n");
            sb.Append("      const r = el.getBoundingClientRect();\n");
            sb.Append("      if (r.width < 190 || r.width > 560 || r.height < 120 || r.height > 840) continue;\n");
            sb.Append("      if (el.querySelector('textarea, [role=\"textbox\"]')) continue;\n");
            sb.Append("      const txt = el.textContent || '';\n");
            sb.Append("      const matches = txt.match(/(Gemini|Claude|Orchestrator)/gi);\n");
            sb.Append("      if (!matches || matches.length < 2) continue;\n");
            sb.Append("      valid.push(el);\n");
            sb.Append("    }\n");
            // Keep innermost matching container if nested
            sb.Append("    return valid.filter(el => !valid.some(other => other !== el && el.contains(other)));\n");
            sb.Append("  }\n");

            sb.Append("  function getMemEffort(baseName) {\n");
            sb.Append("    try { const m = JSON.parse(localStorage.getItem('ag_aura_effort_mem') || '{}'); return m[baseName] || null; } catch(_) { return null; }\n");
            sb.Append("  }\n");
            sb.Append("  function setMemEffort(baseName, tier) {\n");
            sb.Append("    try { const m = JSON.parse(localStorage.getItem('ag_aura_effort_mem') || '{}'); m[baseName] = tier; localStorage.setItem('ag_aura_effort_mem', JSON.stringify(m)); } catch(_) {}\n");
            sb.Append("  }\n");

            sb.Append("  function detectTierIndex(text, labels) {\n");
            sb.Append("    const low = (text || '').toLowerCase();\n");
            sb.Append("    for (let i = 0; i < labels.length; i++) {\n");
            sb.Append("      const l = labels[i].toLowerCase();\n");
            sb.Append("      if (l === 'extra' && low.includes('extra')) return i;\n");
            sb.Append("      if (low.includes(l)) return i;\n");
            sb.Append("    }\n");
            sb.Append("    return -1;\n");
            sb.Append("  }\n");

            sb.Append("  function findUsageAnchor(pop) {\n");
            sb.Append("    const w = document.createTreeWalker(pop, NodeFilter.SHOW_TEXT, null);\n");
            sb.Append("    let tn;\n");
            sb.Append("    while ((tn = w.nextNode())) {\n");
            sb.Append("      const t = (tn.nodeValue || '').trim();\n");
            sb.Append("      if (/^(View usage|查看用量)$/i.test(t)) {\n");
            sb.Append("        let cur = tn.parentElement;\n");
            sb.Append("        while (cur && cur.parentElement && cur.parentElement !== pop) {\n");
            sb.Append("          const parentRect = cur.parentElement.getBoundingClientRect();\n");
            sb.Append("          if (cur.parentElement.children.length >= 3 && parentRect.height >= 160) return cur;\n");
            sb.Append("          cur = cur.parentElement;\n");
            sb.Append("        }\n");
            sb.Append("        return cur;\n");
            sb.Append("      }\n");
            sb.Append("    }\n");
            sb.Append("    return null;\n");
            sb.Append("  }\n");

            sb.Append("  function enhanceSingleModelPopup(pop) {\n");
            sb.Append("    if (!pop || pop.querySelector('.ag-aura-effort-card')) return;\n");
            sb.Append("    pop.dataset.agAuraEnhanced = '1';\n");

            // Mode 1: Native range slider
            sb.Append("    const nativeRange = pop.querySelector('input[type=\"range\"], [role=\"slider\"]');\n");
            sb.Append("    if (nativeRange) {\n");
            sb.Append("      const isInput = nativeRange.tagName === 'INPUT';\n");
            sb.Append("      const minV = Number(isInput ? (nativeRange.min || 0) : (nativeRange.getAttribute('aria-valuemin') || 0));\n");
            sb.Append("      const maxV = Number(isInput ? (nativeRange.max || 3) : (nativeRange.getAttribute('aria-valuemax') || 3));\n");
            sb.Append("      const curV = Number(isInput ? (nativeRange.value || 1) : (nativeRange.getAttribute('aria-valuenow') || 1));\n");
            sb.Append("      const steps = Math.max(2, Math.min(5, Math.round(maxV - minV) + 1));\n");
            sb.Append("      const labels = steps === 4 ? ['Low','Medium','High','Extra'] : (steps === 3 ? ['Low','Medium','High'] : ['Low','High']);\n");
            sb.Append("      const initIdx = Math.max(0, Math.min(steps - 1, Math.round(curV - minV)));\n");
            sb.Append("      nativeRange.classList.add('ag-aura-hidden-native');\n");
            sb.Append("      const card = createEffortCard(steps, initIdx, labels, (idx) => {\n");
            sb.Append("        const targetVal = minV + idx;\n");
            sb.Append("        if (isInput) {\n");
            sb.Append("          const setter = Object.getOwnPropertyDescriptor(HTMLInputElement.prototype, 'value').set;\n");
            sb.Append("          setter.call(nativeRange, String(targetVal));\n");
            sb.Append("          nativeRange.dispatchEvent(new Event('input', { bubbles: true }));\n");
            sb.Append("          nativeRange.dispatchEvent(new Event('change', { bubbles: true }));\n");
            sb.Append("        } else {\n");
            sb.Append("          const rect = nativeRange.getBoundingClientRect();\n");
            sb.Append("          const frac = steps > 1 ? idx / (steps - 1) : 1;\n");
            sb.Append("          const cx = rect.left + frac * rect.width; const cy = rect.top + rect.height / 2;\n");
            sb.Append("          nativeRange.dispatchEvent(new PointerEvent('pointerdown', { bubbles: true, clientX: cx, clientY: cy }));\n");
            sb.Append("          nativeRange.dispatchEvent(new PointerEvent('pointerup', { bubbles: true, clientX: cx, clientY: cy }));\n");
            sb.Append("        }\n");
            sb.Append("      });\n");
            sb.Append("      nativeRange.parentElement.insertBefore(card, nativeRange);\n");
            sb.Append("      return;\n");
            sb.Append("    }\n");

            // Mode 2: Standalone effort buttons
            sb.Append("    const btns = Array.from(pop.querySelectorAll('button, [role=\"radio\"], [role=\"option\"], [role=\"menuitem\"]'));\n");
            sb.Append("    const tierBtns = btns.filter(b => EFFORT_BTN_RE.test((b.textContent || '').trim()) && !MODEL_CTX_RE.test(b.textContent || ''));\n");
            sb.Append("    if (tierBtns.length >= 2 && tierBtns.length <= 5) {\n");
            sb.Append("      const hostBox = tierBtns[0].parentElement;\n");
            sb.Append("      let selIdx = tierBtns.findIndex(b => b.getAttribute('aria-checked') === 'true' || b.getAttribute('aria-selected') === 'true' || b.getAttribute('aria-pressed') === 'true' || b.getAttribute('data-state') === 'checked' || b.getAttribute('data-state') === 'on');\n");
            sb.Append("      if (selIdx < 0) selIdx = Math.min(1, tierBtns.length - 1);\n");
            sb.Append("      const labels = tierBtns.map(b => (b.textContent || '').trim());\n");
            sb.Append("      hostBox.classList.add('ag-aura-hidden-native');\n");
            sb.Append("      const card = createEffortCard(tierBtns.length, selIdx, labels, (idx) => { try { tierBtns[idx].click(); } catch(_){} });\n");
            sb.Append("      hostBox.parentElement.insertBefore(card, hostBox);\n");
            sb.Append("      return;\n");
            sb.Append("    }\n");

            sb.Append("  function fireNativeClick(el) {\n");
            sb.Append("    if (!el) return;\n");
            sb.Append("    try {\n");
            sb.Append("      const r = el.getBoundingClientRect();\n");
            sb.Append("      const cx = r.left + r.width * 0.5; const cy = r.top + r.height * 0.5;\n");
            sb.Append("      el.dispatchEvent(new PointerEvent('pointerdown', { bubbles: true, cancelable: true, clientX: cx, clientY: cy, button: 0 }));\n");
            sb.Append("      el.dispatchEvent(new MouseEvent('mousedown', { bubbles: true, cancelable: true, clientX: cx, clientY: cy, button: 0 }));\n");
            sb.Append("      el.dispatchEvent(new PointerEvent('pointerup', { bubbles: true, cancelable: true, clientX: cx, clientY: cy, button: 0 }));\n");
            sb.Append("      el.dispatchEvent(new MouseEvent('mouseup', { bubbles: true, cancelable: true, clientX: cx, clientY: cy, button: 0 }));\n");
            sb.Append("      el.click();\n");
            sb.Append("    } catch(_) { try { el.click(); } catch(__) {} }\n");
            sb.Append("  }\n");

            // Collect model rows inside popup using official data-testid first, with text fallback
            sb.Append("    let modelRows = Array.from(pop.querySelectorAll('[data-testid=\"model-selector-effort-group-row\"]'));\n");
            sb.Append("    if (modelRows.length === 0) {\n");
            sb.Append("      const rowCands = Array.from(pop.querySelectorAll('button, [role=\"menuitem\"], [role=\"option\"], [role=\"menuitemradio\"], div[tabindex], li'));\n");
            sb.Append("      const rawModelRows = rowCands.filter(el => {\n");
            sb.Append("        const t = (el.textContent || '').replace(/\\s+/g, ' ').trim();\n");
            sb.Append("        if (!MODEL_NAME_RE.test(t) || t.length > 95) return false;\n");
            sb.Append("        const mCount = (t.match(/(Gemini|Claude|Orchestrator)/gi) || []).length;\n");
            sb.Append("        return mCount === 1;\n");
            sb.Append("      });\n");
            sb.Append("      modelRows = rawModelRows.filter(el => !rawModelRows.some(other => other !== el && el.contains(other)));\n");
            sb.Append("    }\n");

            sb.Append("    function isRowSelected(row) {\n");
            sb.Append("      if (!row) return false;\n");
            sb.Append("      if (row.getAttribute('aria-checked') === 'true' || row.getAttribute('aria-selected') === 'true' || row.getAttribute('data-state') === 'checked') return true;\n");
            sb.Append("      try {\n");
            sb.Append("        const fk = Object.keys(row).find(k => k.startsWith('__reactFiber$'));\n");
            sb.Append("        let f = fk ? row[fk] : null;\n");
            sb.Append("        for (let i = 0; i < 4 && f; i++) {\n");
            sb.Append("          if (f.memoizedProps && f.memoizedProps.selected === true) return true;\n");
            sb.Append("          f = f.return;\n");
            sb.Append("        }\n");
            sb.Append("      } catch(_) {}\n");
            sb.Append("      return false;\n");
            sb.Append("    }\n");

            sb.Append("    function getActiveModelRow() {\n");
            sb.Append("      const rowsNow = Array.from(pop.querySelectorAll('[data-testid=\"model-selector-effort-group-row\"]'));\n");
            sb.Append("      const list = rowsNow.length > 0 ? rowsNow : modelRows;\n");
            sb.Append("      let hit = list.find(isRowSelected);\n");
            sb.Append("      if (!hit) {\n");
            sb.Append("        const cBtn = document.querySelector('button[data-model-label]') || Array.from(document.querySelectorAll('button')).find(b => MODEL_CTX_RE.test(b.textContent || '') && !pop.contains(b));\n");
            sb.Append("        const cTxt = cBtn ? (cBtn.getAttribute('data-model-label') || cBtn.textContent || '') : '';\n");
            sb.Append("        if (cTxt) {\n");
            sb.Append("          hit = list.find(r => {\n");
            sb.Append("            const b = r.getAttribute('data-model-base');\n");
            sb.Append("            if (b && cTxt.toLowerCase().includes(b.toLowerCase())) return true;\n");
            sb.Append("            const m = (r.textContent || '').match(MODEL_NAME_RE);\n");
            sb.Append("            return m && cTxt.toLowerCase().includes(m[1].toLowerCase());\n");
            sb.Append("          });\n");
            sb.Append("        }\n");
            sb.Append("      }\n");
            sb.Append("      return hit || list[0] || null;\n");
            sb.Append("    }\n");

            sb.Append("    const composerBtn = document.querySelector('button[data-model-label]') || Array.from(document.querySelectorAll('button')).find(b => MODEL_CTX_RE.test(b.textContent || '') && !pop.contains(b));\n");
            sb.Append("    const composerTxt = composerBtn ? (composerBtn.getAttribute('data-model-label') || composerBtn.textContent || '') : '';\n");
            sb.Append("    let activeRow = getActiveModelRow();\n");
            sb.Append("    const activeMatch = activeRow ? (activeRow.textContent || '').match(MODEL_NAME_RE) : null;\n");
            sb.Append("    const activeBase = (activeRow && activeRow.getAttribute('data-model-base')) || (activeMatch ? activeMatch[1] : 'Gemini 4');\n");

            sb.Append("    const labels4 = ['Low', 'Medium', 'High', 'Extra'];\n");
            sb.Append("    let initIdx4 = detectTierIndex(composerTxt || (activeRow ? activeRow.textContent : ''), labels4);\n");
            sb.Append("    if (initIdx4 < 0) {\n");
            sb.Append("      const saved = getMemEffort(activeBase);\n");
            sb.Append("      initIdx4 = saved ? detectTierIndex(saved, labels4) : 1;\n");
            sb.Append("      if (initIdx4 < 0) initIdx4 = 1;\n");
            sb.Append("    }\n");

            // Insert Effort Card right above 'View usage' / '查看用量'
            sb.Append("    const usageAnchor = pop.querySelector('[data-testid=\"model-selector-view-usage\"]') || findUsageAnchor(pop);\n");
            sb.Append("    const card4 = createEffortCard(4, initIdx4, labels4, (idx) => {\n");
            sb.Append("      const curRow = getActiveModelRow() || activeRow;\n");
            sb.Append("      const curBase = (curRow && curRow.getAttribute('data-model-base')) || activeBase;\n");
            sb.Append("      const targetLabel = labels4[idx];\n");
            sb.Append("      const fullTarget = targetLabel === 'Extra' ? 'Extra High' : targetLabel;\n");
            sb.Append("      setMemEffort(curBase, fullTarget);\n");

            sb.Append("      function findNativeTierItem(targetIdx) {\n");
            sb.Append("        const allEls = Array.from(document.querySelectorAll('[role=\"menuitemradio\"], [role=\"menuitem\"], [role=\"option\"]'));\n");
            sb.Append("        const tierEls = allEls.filter(el => {\n");
            sb.Append("          if (el.closest('.ag-aura-effort-card') || el.hasAttribute('data-model-base')) return false;\n");
            sb.Append("          const t = (el.textContent || '').replace(/\\s+/g, ' ').trim();\n");
            sb.Append("          return EFFORT_BTN_RE.test(t);\n");
            sb.Append("        });\n");
            sb.Append("        if (tierEls.length === 0) return null;\n");
            sb.Append("        const exact = tierEls.find(el => detectTierIndex((el.textContent || '').trim(), labels4) === targetIdx);\n");
            sb.Append("        if (exact) return exact;\n");
            // Fallback to closest available effort tier if this model has fewer tiers (e.g. only Medium/High)
            sb.Append("        let best = tierEls[0]; let bestDist = 99;\n");
            sb.Append("        for (const el of tierEls) {\n");
            sb.Append("          const ti = detectTierIndex((el.textContent || '').trim(), labels4);\n");
            sb.Append("          if (ti >= 0 && Math.abs(ti - targetIdx) < bestDist) { bestDist = Math.abs(ti - targetIdx); best = el; }\n");
            sb.Append("        }\n");
            sb.Append("        return best;\n");
            sb.Append("      }\n");

            sb.Append("      const immediate = findNativeTierItem(idx);\n");
            sb.Append("      if (immediate) { fireNativeClick(immediate); return; }\n");

            sb.Append("      if (curRow) {\n");
            sb.Append("        try {\n");
            sb.Append("          const r = curRow.getBoundingClientRect();\n");
            sb.Append("          const cx = r.left + r.width * 0.5; const cy = r.top + r.height * 0.5;\n");
            sb.Append("          curRow.focus();\n");
            sb.Append("          curRow.dispatchEvent(new PointerEvent('pointerenter', { bubbles: true, clientX: cx, clientY: cy }));\n");
            sb.Append("          curRow.dispatchEvent(new MouseEvent('mouseenter', { bubbles: true, clientX: cx, clientY: cy }));\n");
            sb.Append("          curRow.dispatchEvent(new MouseEvent('mouseover', { bubbles: true, clientX: cx, clientY: cy }));\n");
            sb.Append("          curRow.dispatchEvent(new MouseEvent('mousemove', { bubbles: true, clientX: cx, clientY: cy }));\n");
            sb.Append("          curRow.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowRight', code: 'ArrowRight', bubbles: true }));\n");
            sb.Append("        } catch(_) {}\n");
            sb.Append("        let tries = 0;\n");
            sb.Append("        const poll = setInterval(() => {\n");
            sb.Append("          tries++;\n");
            sb.Append("          const hit = findNativeTierItem(idx);\n");
            sb.Append("          if (hit) {\n");
            sb.Append("            clearInterval(poll);\n");
            sb.Append("            fireNativeClick(hit);\n");
            sb.Append("          } else if (tries >= 14) {\n");
            sb.Append("            clearInterval(poll);\n");
            sb.Append("          }\n");
            sb.Append("        }, 35);\n");
            sb.Append("      }\n");
            sb.Append("    });\n");

            sb.Append("    if (usageAnchor && usageAnchor.parentElement) {\n");
            sb.Append("      usageAnchor.parentElement.insertBefore(card4, usageAnchor);\n");
            sb.Append("    } else {\n");
            sb.Append("      pop.appendChild(card4);\n");
            sb.Append("    }\n");
            sb.Append("  }\n");

            sb.Append("  function enhanceModelMenus() {\n");
            sb.Append("    const popups = findModelPopups();\n");
            sb.Append("    for (const pop of popups) { enhanceSingleModelPopup(pop); }\n");
            sb.Append("  }\n");

            sb.Append("  function processNode(root) {\n");
            sb.Append("    if (!root) return;\n");
            sb.Append("    if (root.nodeType === 3) {\n");
            sb.Append("      if (isExcluded(root.parentElement)) return;\n");
            sb.Append("      const tr = translateStr(root.nodeValue);\n");
            sb.Append("      if (tr !== null && tr !== root.nodeValue) {\n");
            sb.Append("        if (!origText.has(root)) origText.set(root, root.nodeValue);\n");
            sb.Append("        root.nodeValue = tr;\n");
            sb.Append("      }\n");
            sb.Append("      styleTierElement(root.parentElement);\n");
            sb.Append("      return;\n");
            sb.Append("    }\n");
            sb.Append("    if (root.nodeType !== 1) return;\n");
            sb.Append("    translateAttr(root, 'placeholder');\n");
            sb.Append("    translateAttr(root, 'title');\n");
            sb.Append("    translateAttr(root, 'aria-label');\n");
            sb.Append("    if (isExcluded(root)) return;\n");
            sb.Append("    const els = root.querySelectorAll ? root.querySelectorAll('[placeholder],[title],[aria-label],span,div,p') : [];\n");
            sb.Append("    for (const el of els) {\n");
            sb.Append("      translateAttr(el, 'placeholder');\n");
            sb.Append("      translateAttr(el, 'title');\n");
            sb.Append("      translateAttr(el, 'aria-label');\n");
            sb.Append("      styleTierElement(el);\n");
            sb.Append("    }\n");
            sb.Append("    const walker = document.createTreeWalker(root, NodeFilter.SHOW_TEXT, null);\n");
            sb.Append("    let n;\n");
            sb.Append("    while ((n = walker.nextNode())) {\n");
            sb.Append("      if (isExcluded(n.parentElement)) continue;\n");
            sb.Append("      const tr = translateStr(n.nodeValue);\n");
            sb.Append("      if (tr !== null && tr !== n.nodeValue) {\n");
            sb.Append("        if (!origText.has(n)) origText.set(n, n.nodeValue);\n");
            sb.Append("        n.nodeValue = tr;\n");
            sb.Append("      }\n");
            sb.Append("      styleTierElement(n.parentElement);\n");
            sb.Append("    }\n");
            sb.Append("  }\n");

            sb.Append("  let rafId = 0;\n");
            sb.Append("  const pending = new Set();\n");
            sb.Append("  function flush() {\n");
            sb.Append("    rafId = 0;\n");
            sb.Append("    pending.forEach(node => processNode(node));\n");
            sb.Append("    pending.clear();\n");
            sb.Append("    /* effort slider added in v2.0.0 */\n");
            sb.Append("  }\n");
            sb.Append("  function schedule(node) {\n");
            sb.Append("    pending.add(node);\n");
            sb.Append("    if (!rafId) rafId = requestAnimationFrame(flush);\n");
            sb.Append("  }\n");
            sb.Append("  const observer = new MutationObserver(muts => {\n");
            sb.Append("    for (const m of muts) {\n");
            sb.Append("      if (m.type === 'characterData') schedule(m.target);\n");
            sb.Append("      else if (m.addedNodes) { for (const a of m.addedNodes) schedule(a); }\n");
            sb.Append("    }\n");
            sb.Append("  });\n");
            sb.Append("  function onDocClick() {\n");
            sb.Append("    setTimeout(enhanceModelMenus, 40);\n");
            sb.Append("    setTimeout(enhanceModelMenus, 140);\n");
            sb.Append("  }\n");
            sb.Append("  function start() {\n");
            sb.Append("    if (!document.body) { setTimeout(start, 80); return; }\n");
            sb.Append("    processNode(document.body);\n");
            sb.Append("    /* effort slider added in v2.0.0 */\n");
            sb.Append("    observer.observe(document.body, { childList: true, subtree: true, characterData: true });\n");
            sb.Append("    document.addEventListener('click', onDocClick, true);\n");
            sb.Append("  }\n");
            sb.Append("  window.__agAuraZhRestore = function() {\n");
            sb.Append("    try { observer.disconnect(); } catch(e) {}\n");
            sb.Append("    try { document.removeEventListener('click', onDocClick, true); } catch(e) {}\n");
            sb.Append("    activeRafs.forEach(id => { try { cancelAnimationFrame(id); } catch(_){} });\n");
            sb.Append("    activeRafs.clear();\n");
            sb.Append("    document.querySelectorAll('.ag-aura-effort-card').forEach(el => { try { el.remove(); } catch(_){} });\n");
            sb.Append("    document.querySelectorAll('.ag-aura-hidden-native').forEach(el => el.classList.remove('ag-aura-hidden-native'));\n");
            sb.Append("    document.querySelectorAll('[data-ag-aura-enhanced]').forEach(el => delete el.dataset.agAuraEnhanced);\n");
            sb.Append("    document.querySelectorAll('.ag-aura-tier-low,.ag-aura-tier-medium,.ag-aura-tier-high,.ag-aura-tier-extra').forEach(el => el.classList.remove('ag-aura-tier-low','ag-aura-tier-medium','ag-aura-tier-high','ag-aura-tier-extra'));\n");
            sb.Append("    const st = document.getElementById('ag-aura-prism-style'); if (st) st.remove();\n");
            sb.Append("    origText.forEach((val, node) => { try { node.nodeValue = val; } catch(e) {} });\n");
            sb.Append("    origAttr.forEach((attrs, el) => { for (const k in attrs) { try { el.setAttribute(k, attrs[k]); } catch(e) {} } });\n");
            sb.Append("    origText.clear(); origAttr.clear();\n");
            sb.Append("    delete window.__agAuraZhRestore;\n");
            sb.Append("  };\n");
            sb.Append("  start();\n");
            sb.Append("})();");
            return sb.ToString();
        }

        private static string JsonEscape(string s)
        {
            var sb = new StringBuilder(s.Length + 32);
            sb.Append('"');
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20) sb.AppendFormat("\\u{0:x4}", (int)c);
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
            return sb.ToString();
        }
    }
}
