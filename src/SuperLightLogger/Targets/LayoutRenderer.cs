using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using Microsoft.Extensions.Logging;

namespace SuperLightLogger
{
    /// <summary>
    /// NLog 互換のレイアウト/パステンプレートを解析・描画する。
    /// 解析はコンストラクタで1回だけ行い、描画時はコンパイル済みデリゲート配列を回すだけ。
    /// リフレクション・動的コード生成を一切使用しないためネイティブ AOT で安全。
    /// </summary>
    internal sealed class LayoutRenderer
    {
        private readonly Action<LogEvent, StringBuilder>[] _segments;

        // パス区切り / Windows 予約文字を含む文字を `_` に置換する Set。
        // sanitizeForFilePath モードの ${logger} 等のレンダリングで使用してパストラバーサルを防ぐ。
        // 判定は文字コードを添字にした参照表で O(1) にする (毎 Write のパス描画で 1 文字ごとに
        // 配列を線形探索していたのを置換)。無効文字は OS ごとに Path.GetInvalidFileNameChars() が返す集合のまま。
        private static readonly bool[] _invalidFileNameCharTable = BuildInvalidFileNameCharTable();

        public string Template { get; }

        /// <summary>
        /// レイアウトテンプレートをパースして描画用デリゲートを構築する。
        /// </summary>
        /// <param name="template">テンプレート文字列 (NLog 互換)。</param>
        /// <param name="sanitizeForFilePath">
        /// <c>true</c> ならファイルパス用モードで、<c>${logger}</c> / <c>${threadname}</c> / <c>${message}</c>
        /// など外部入力を含むトークンを描画する際に <c>/</c> <c>\</c> <c>:</c> および
        /// <see cref="Path.GetInvalidFileNameChars"/> をすべて <c>_</c> に置換する。
        /// FileName / ArchiveFileName 用 LayoutRenderer のみ <c>true</c> にすること。
        /// (デフォルトは <c>false</c> で旧挙動互換、log 行のレイアウト用にはこちらを使う。)
        /// </param>
        public LayoutRenderer(string template, bool sanitizeForFilePath = false)
            : this(template, sanitizeForFilePath, wildcardTimeTokens: false)
        {
        }

        /// <summary>wildcardTimeTokens モードで日時トークンの位置に出力する番兵文字 (制御文字なので通常の値と衝突しない)。</summary>
        internal const char TimeWildcardSentinel = '\u0001';

        /// <summary>
        /// <paramref name="wildcardTimeTokens"/> が <c>true</c> なら、日時トークン
        /// (<c>${date}</c> / <c>${shortdate}</c> / <c>${longdate}</c> / <c>${time}</c>) を
        /// <see cref="TimeWildcardSentinel"/> として描画する。
        /// 動的 FileName の保持掃除で「同じロガー・レベル等の過去期間ファイル」だけを列挙する検索パターンを
        /// 作るために使う。日時以外のトークンは通常どおり (パス無害化込みで) 描画する。
        /// </summary>
        internal LayoutRenderer(string template, bool sanitizeForFilePath, bool wildcardTimeTokens)
        {
            Template = template ?? string.Empty;
            var list = new List<Action<LogEvent, StringBuilder>>();
            Parse(Template, list, sanitizeForFilePath, wildcardTimeTokens);
            _segments = list.ToArray();
        }

        // ${logger} 等の外部入力トークンを file path コンテキストで append するときのサニタイズ。
        // パス区切り (/, \, :) と Path.GetInvalidFileNameChars() をすべて '_' に置換する。
        // これにより LogManager.GetLogger("../../etc/passwd") のような攻撃で
        // 任意パスへの書き込みが起きないようにする。
        private static void AppendPathSafe(StringBuilder sb, string? raw)
        {
            if (string.IsNullOrEmpty(raw)) return;

            int trimmedLength = raw!.Length;
            while (trimmedLength > 0 && raw[trimmedLength - 1] == ' ')
                trimmedLength--;
            if ((trimmedLength == 1 && raw[0] == '.')
                || (trimmedLength == 2 && raw[0] == '.' && raw[1] == '.'))
            {
                sb.Append('_');
                return;
            }

            // Win32 は拡張子や末尾の空白・ピリオドがあっても予約デバイス名として扱う。
            // 先頭へ '_' を付ければ元の識別性を残しつつ通常ファイル名になる。
            if (IsWindowsReservedDeviceName(raw))
            {
                sb.Append('_');
            }

            foreach (char c in raw!)
            {
                if (c == '/' || c == '\\' || c == ':')
                {
                    sb.Append('_');
                }
                else if (IsInvalidFileNameChar(c))
                {
                    sb.Append('_');
                }
                else
                {
                    sb.Append(c);
                }
            }
        }

        /// <summary>
        /// <see cref="Path.GetInvalidFileNameChars"/> の結果から、最大文字コード + 1 の長さの参照表を作る。
        /// 表の範囲外の文字は無効文字集合に含まれないので常に有効扱いでよい。
        /// </summary>
        private static bool[] BuildInvalidFileNameCharTable()
        {
            char[] invalid = Path.GetInvalidFileNameChars();
            int max = 0;
            foreach (char c in invalid)
            {
                if (c > max) max = c;
            }

            var table = new bool[max + 1];
            foreach (char c in invalid)
            {
                table[c] = true;
            }
            return table;
        }

        private static bool IsInvalidFileNameChar(char c)
        {
            bool[] table = _invalidFileNameCharTable;
            return c < table.Length && table[c];
        }

        private static bool IsWindowsReservedDeviceName(string raw)
        {
            int candidateLength = raw.Length;
            while (candidateLength > 0
                && (raw[candidateLength - 1] == ' ' || raw[candidateLength - 1] == '.'))
                candidateLength--;
            int dot = raw.IndexOf('.', 0, candidateLength);
            int stemLength = dot >= 0 ? dot : candidateLength;

            if (stemLength == 3
                && (string.Compare(raw, 0, "CON", 0, 3, StringComparison.OrdinalIgnoreCase) == 0
                    || string.Compare(raw, 0, "PRN", 0, 3, StringComparison.OrdinalIgnoreCase) == 0
                    || string.Compare(raw, 0, "AUX", 0, 3, StringComparison.OrdinalIgnoreCase) == 0
                    || string.Compare(raw, 0, "NUL", 0, 3, StringComparison.OrdinalIgnoreCase) == 0))
            {
                return true;
            }

            if (stemLength != 4) return false;
            bool numberedDevice = string.Compare(raw, 0, "COM", 0, 3, StringComparison.OrdinalIgnoreCase) == 0
                || string.Compare(raw, 0, "LPT", 0, 3, StringComparison.OrdinalIgnoreCase) == 0;
            return numberedDevice && raw[3] >= '1' && raw[3] <= '9';
        }

        public string Render(in LogEvent ev)
        {
            var sb = new StringBuilder(256);
            Render(in ev, sb);
            return sb.ToString();
        }

        public void Render(in LogEvent ev, StringBuilder sb)
        {
            for (int i = 0; i < _segments.Length; i++)
                _segments[i](ev, sb);
        }

        // ───────────── パーサ ─────────────

        private static void Parse(string template, List<Action<LogEvent, StringBuilder>> output, bool sanitizeForFilePath = false, bool wildcardTimeTokens = false)
        {
            int i = 0;
            var literal = new StringBuilder();

            while (i < template.Length)
            {
                char c = template[i];

                if (c == '$' && i + 1 < template.Length && template[i + 1] == '{')
                {
                    FlushLiteral(literal, output);
                    i += 2; // skip ${
                    var spec = ReadBalancedSpec(template, ref i);
                    output.Add(BuildRenderer(spec, sanitizeForFilePath, wildcardTimeTokens));
                }
                else if (c == '\\' && i + 1 < template.Length
                    && (template[i + 1] == '$' || template[i + 1] == '\\'))
                {
                    // トップレベルの最小限エスケープ: \$ → $, \\ → \
                    // Windows パステンプレート (C:\Users\... 等) を壊さないため、
                    // \: や \U など他の文字は escape として扱わない。
                    // ${...} 内のパラメータ値の \: 等は ParseParameters/Unescape 側で処理する。
                    literal.Append(template[i + 1]);
                    i += 2;
                }
                else
                {
                    literal.Append(c);
                    i++;
                }
            }

            FlushLiteral(literal, output);
        }

        private static void FlushLiteral(StringBuilder literal, List<Action<LogEvent, StringBuilder>> output)
        {
            if (literal.Length == 0) return;
            string lit = literal.ToString();
            literal.Clear();
            output.Add((_, sb) => sb.Append(lit));
        }

        /// <summary>
        /// <c>${</c> の直後から閉じ <c>}</c> までを、ネストとエスケープを考慮して読み取る。
        /// </summary>
        private static string ReadBalancedSpec(string template, ref int i)
        {
            var sb = new StringBuilder();
            int depth = 1;
            while (i < template.Length && depth > 0)
            {
                char c = template[i];
                if (c == '\\' && i + 1 < template.Length)
                {
                    sb.Append(c);
                    sb.Append(template[i + 1]);
                    i += 2;
                    continue;
                }
                if (c == '$' && i + 1 < template.Length && template[i + 1] == '{')
                {
                    sb.Append('$').Append('{');
                    i += 2;
                    depth++;
                    continue;
                }
                if (c == '}')
                {
                    depth--;
                    if (depth == 0) { i++; break; }
                    sb.Append(c);
                    i++;
                    continue;
                }
                sb.Append(c);
                i++;
            }
            return sb.ToString();
        }

        private static Action<LogEvent, StringBuilder> BuildRenderer(string spec, bool sanitizeForFilePath = false, bool wildcardTimeTokens = false)
        {
            // name と body を最初の未エスケープの ':' で分割
            int firstColon = FindFirstSeparator(spec, ':');
            string name;
            string? body;
            if (firstColon < 0)
            {
                name = spec.Trim();
                body = null;
            }
            else
            {
                name = spec.Substring(0, firstColon).Trim();
                body = spec.Substring(firstColon + 1);
            }

            string lowerName = name.ToLowerInvariant();
            if (wildcardTimeTokens
                && (lowerName == "longdate" || lowerName == "shortdate" || lowerName == "time" || lowerName == "date"))
            {
                // '*' そのものではなく番兵文字を出し、ロガー名等に含まれる '*' と区別する
                // (非 Windows では '*' がファイル名に使えるため)。glob への変換は呼出し側が行う。
                return (_, sb) => sb.Append(TimeWildcardSentinel);
            }

            switch (lowerName)
            {
                case "longdate":
                    return (e, sb) => AppendDate(sb, e.Timestamp, "yyyy-MM-dd HH:mm:ss.ffff");
                case "shortdate":
                    return (e, sb) => AppendDate(sb, e.Timestamp, "yyyy-MM-dd");
                case "time":
                    return (e, sb) => AppendDate(sb, e.Timestamp, "HH:mm:ss.fff");
                case "date":
                    return BuildDateRenderer(body);
                case "level":
                    return BuildLevelRenderer(body);
                case "logger":
                    return sanitizeForFilePath
                        ? (Action<LogEvent, StringBuilder>)((e, sb) => AppendPathSafe(sb, e.Logger))
                        : (Action<LogEvent, StringBuilder>)((e, sb) => sb.Append(e.Logger));
                case "message":
                    return sanitizeForFilePath
                        ? (Action<LogEvent, StringBuilder>)((e, sb) => AppendPathSafe(sb, e.Message))
                        : (Action<LogEvent, StringBuilder>)((e, sb) => sb.Append(e.Message));
                case "exception":
                    return BuildExceptionRenderer(body, sanitizeForFilePath);
                case "newline":
                    return (_, sb) => sb.Append(Environment.NewLine);
                case "threadid":
                    return (e, sb) => AppendInt32(sb, e.ThreadId);
                case "threadname":
                    // Thread.CurrentThread.Name を render 時に読むと Async モードでバックグラウンドワーカー名になる。
                    // LogEvent.ThreadName は呼び出し元スレッドでキャプチャ済みなのでそちらを使う。
                    return sanitizeForFilePath
                        ? (Action<LogEvent, StringBuilder>)((e, sb) => AppendPathSafe(sb, e.ThreadName ?? string.Empty))
                        : (Action<LogEvent, StringBuilder>)((e, sb) => sb.Append(e.ThreadName ?? string.Empty));
                case "processname":
                    return BuildProcessNameRenderer();
                case "processid":
                    return BuildProcessIdRenderer();
                case "machinename":
                    return (_, sb) => sb.Append(Environment.MachineName);
                case "basedir":
                    return (_, sb) => sb.Append(AppContext.BaseDirectory);
                case "tempdir":
                    return (_, sb) => sb.Append(Path.GetTempPath());
                case "onexception":
                    return BuildOnExceptionRenderer(body, sanitizeForFilePath, wildcardTimeTokens);
                default:
                    // 未知のレンダラ → リテラル化
                    string fallback = "${" + spec + "}";
                    return (_, sb) => sb.Append(fallback);
            }
        }

        // 未エスケープ・未ネストの位置で sep を探す
        private static int FindFirstSeparator(string s, char sep, int startIndex = 0)
        {
            int depth = 0;
            for (int i = startIndex; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '\\' && i + 1 < s.Length)
                {
                    i++;
                    continue;
                }
                if (c == '$' && i + 1 < s.Length && s[i + 1] == '{')
                {
                    depth++;
                    i++;
                    continue;
                }
                if (c == '}')
                {
                    if (depth > 0) depth--;
                    continue;
                }
                if (depth == 0 && c == sep) return i;
            }
            return -1;
        }

        private static Dictionary<string, string> ParseParameters(string body)
        {
            // body は "key1=value1:key2=value2" 形式
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            int i = 0;
            while (i < body.Length)
            {
                int eq = FindFirstSeparator(body, '=', i);
                if (eq < 0) break;
                string key = body.Substring(i, eq - i).Trim();
                i = eq + 1;

                int sep = FindFirstSeparator(body, ':', i);
                string value;
                if (sep < 0)
                {
                    value = Unescape(body.Substring(i));
                    i = body.Length;
                }
                else
                {
                    value = Unescape(body.Substring(i, sep - i));
                    i = sep + 1;
                }
                if (key.Length > 0) dict[key] = value;
            }
            return dict;
        }

        private static string Unescape(string s)
        {
            if (s.IndexOf('\\') < 0) return s;
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] == '\\' && i + 1 < s.Length)
                {
                    sb.Append(s[i + 1]);
                    i++;
                }
                else
                {
                    sb.Append(s[i]);
                }
            }
            return sb.ToString();
        }

        // ───────────── 個別レンダラ ─────────────

        private static Action<LogEvent, StringBuilder> BuildDateRenderer(string? body)
        {
            string format = "yyyy-MM-dd HH:mm:ss.ffff";
            if (body != null)
            {
                var p = ParseParameters(body);
                if (p.TryGetValue("format", out var f) && f.Length > 0) format = f;
            }
            return (e, sb) => AppendDate(sb, e.Timestamp, format);
        }

        /// <summary>
        /// 整数を InvariantCulture で追記する。既定レイアウトの ${threadid} は毎行描画されるため、
        /// net5.0 以降では stackalloc 上で書式化して一時 string を作らない。
        /// (<c>StringBuilder.Append(int)</c> は現在カルチャを使うので出力互換のため使わない)
        /// </summary>
        private static void AppendInt32(StringBuilder sb, int value)
        {
#if NET5_0_OR_GREATER
            // int の最大桁数は符号込み 11 文字なので 16 文字で必ず収まる。
            Span<char> buffer = stackalloc char[16];
            if (value.TryFormat(buffer, out int written, default, CultureInfo.InvariantCulture))
            {
                sb.Append(buffer.Slice(0, written));
                return;
            }
#endif
            sb.Append(value.ToString(CultureInfo.InvariantCulture));
        }

        private static void AppendDate(StringBuilder sb, DateTime value, string format)
        {
#if NET5_0_OR_GREATER
            // 通常の書式は一時文字列を作らず追加し、長い書式では二重の書式処理を避ける。
            Span<char> buffer = stackalloc char[128];
            if (format.Length <= buffer.Length
                && value.TryFormat(buffer, out int written, format, CultureInfo.InvariantCulture))
            {
                sb.Append(buffer.Slice(0, written));
                return;
            }
#endif
            sb.Append(value.ToString(format, CultureInfo.InvariantCulture));
        }

        private static Action<LogEvent, StringBuilder> BuildLevelRenderer(string? body)
        {
            bool upper = false;
            bool lower = false;
            int padding = 0;
            if (body != null)
            {
                var p = ParseParameters(body);
                if (p.TryGetValue("uppercase", out var u) && bool.TryParse(u, out var uv)) upper = uv;
                if (p.TryGetValue("lowercase", out var l) && bool.TryParse(l, out var lv)) lower = lv;
                if (p.TryGetValue("padding", out var pad)
                    && int.TryParse(pad, NumberStyles.Integer, CultureInfo.InvariantCulture, out var pv)) padding = pv;
            }

            // ルックアップテーブルで毎ログ行の ToUpperInvariant/PadLeft 等のアロケーションを除去。
            // LogLevel の値域は 0 (Trace) 〜 6 (None) の 7 要素。
            var table = new string[7];
            for (int lv = 0; lv <= 6; lv++)
            {
                string s = LevelToString((LogLevel)lv);
                if (upper) s = s.ToUpperInvariant();
                else if (lower) s = s.ToLowerInvariant();
                if (padding > 0) s = s.PadLeft(padding);
                else if (padding < 0) s = s.PadRight(-padding);
                table[lv] = s;
            }
            return (e, sb) =>
            {
                int idx = (int)e.Level;
                sb.Append((idx >= 0 && idx < table.Length) ? table[idx] : "Unknown");
            };
        }

        private static string LevelToString(LogLevel level)
        {
            switch (level)
            {
                case LogLevel.Trace: return "Trace";
                case LogLevel.Debug: return "Debug";
                case LogLevel.Information: return "Info";
                case LogLevel.Warning: return "Warn";
                case LogLevel.Error: return "Error";
                case LogLevel.Critical: return "Fatal";
                case LogLevel.None: return "None";
                default: return "Unknown";
            }
        }

        private static Action<LogEvent, StringBuilder> BuildExceptionRenderer(string? body, bool sanitizeForFilePath)
        {
            string format = "tostring";
            if (body != null)
            {
                var p = ParseParameters(body);
                if (p.TryGetValue("format", out var f) && f.Length > 0) format = f;
            }
            string fmt = format.ToLowerInvariant();
            return (e, sb) =>
            {
                if (e.Exception == null) return;
                string? value;
                switch (fmt)
                {
                    case "message":
                        value = e.Exception.Message;
                        break;
                    case "type":
                        value = e.Exception.GetType().FullName;
                        break;
                    case "stacktrace":
                        value = e.Exception.StackTrace;
                        break;
                    default: // tostring を含む既定動作
                        value = e.Exception.ToString();
                        break;
                }
                if (sanitizeForFilePath) AppendPathSafe(sb, value);
                else sb.Append(value);
            };
        }

        private static Action<LogEvent, StringBuilder> BuildOnExceptionRenderer(string? body, bool sanitizeForFilePath, bool wildcardTimeTokens)
        {
            if (string.IsNullOrEmpty(body)) return (_, _) => { };
            var inner = new List<Action<LogEvent, StringBuilder>>();
            // 入れ子の日時トークンも番兵化しないと、保持掃除の検索パターンに具体的な日付が残る。
            Parse(body!, inner, sanitizeForFilePath, wildcardTimeTokens);
            var arr = inner.ToArray();
            return (e, sb) =>
            {
                if (e.Exception != null)
                {
                    for (int i = 0; i < arr.Length; i++) arr[i](e, sb);
                }
            };
        }

        private static Action<LogEvent, StringBuilder> BuildProcessNameRenderer()
        {
            string name;
            try
            {
                using var p = Process.GetCurrentProcess();
                name = p.ProcessName;
            }
            catch
            {
                name = "Unknown";
            }
            return (_, sb) => sb.Append(name);
        }

        private static Action<LogEvent, StringBuilder> BuildProcessIdRenderer()
        {
            int id;
            try
            {
                using var p = Process.GetCurrentProcess();
                id = p.Id;
            }
            catch
            {
                id = 0;
            }
            string text = id.ToString(CultureInfo.InvariantCulture);
            return (_, sb) => sb.Append(text);
        }
    }
}
