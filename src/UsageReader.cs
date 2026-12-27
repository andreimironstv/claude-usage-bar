using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace ClaudeUsageBar
{
    public sealed class ReadResult
    {
        public UsageSnapshot Snapshot;
        public string Error;
        /// <summary>true: the command consumed tokens, so it must not run automatically any more.</summary>
        public bool MustStop;

        public static ReadResult Fail(string error)
        {
            return new ReadResult { Error = error };
        }
    }

    /// <summary>
    /// Asks the official Claude Code CLI how much of the subscription was used. Authentication stays
    /// entirely in the CLI: the widget never reads or stores a token.
    /// </summary>
    public static class UsageReader
    {
        const string Arguments = "-p \"/usage\" --output-format json --no-session-persistence --safe-mode";
        const int TimeoutMs = 30000;

        public static ReadResult Read()
        {
            string cli = FindCli();
            if (cli == null) return ReadResult.Fail(L.T("Claude Code was not found. Install it and sign in.", "Claude Code nu a fost găsit. Instalează-l și conectează-te."));

            try
            {
                using (Process process = Process.Start(StartInfo(cli)))
                {
                    process.StandardInput.Close();
                    try { process.PriorityClass = ProcessPriorityClass.BelowNormal; }
                    catch (InvalidOperationException) { } // already finished

                    Task<string> output = process.StandardOutput.ReadToEndAsync();
                    Task<string> errors = process.StandardError.ReadToEndAsync();
                    if (!process.WaitForExit(TimeoutMs))
                    {
                        try { process.Kill(); } catch (InvalidOperationException) { }
                        return ReadResult.Fail(L.T("Claude Code did not respond within 30 seconds.", "Claude Code nu a răspuns în 30 de secunde."));
                    }
                    // A child process could keep the stream open after exit; do not wait forever.
                    if (!Task.WaitAll(new Task[] { output, errors }, 5000))
                        return ReadResult.Fail(L.T("Claude Code returned an incomplete response.", "Claude Code a dat un răspuns incomplet."));
                    return Interpret(output.Result, errors.Result, DateTime.Now);
                }
            }
            catch (Exception e)
            {
                return ReadResult.Fail(L.T("Usage could not be read: ", "Limitele nu au putut fi citite: ") + e.Message);
            }
        }

        public static ReadResult Interpret(string output, string errors, DateTime now)
        {
            IDictionary<string, object> json;
            try { json = new JavaScriptSerializer().DeserializeObject(output) as IDictionary<string, object>; }
            catch (ArgumentException) { json = null; }
            catch (InvalidOperationException) { json = null; }

            if (json == null)
                return ReadResult.Fail(L.T("Claude Code returned an unexpected response. ", "Claude Code a dat un răspuns neașteptat. ") + FirstLine(errors));

            // If a future version stopped recognizing /usage, the text would reach the model as a prompt
            // and use up the very limit shown here. At the first sign of that, automatic reading stops.
            if (Number(json, "num_turns") > 0 || Number(json, "total_cost_usd") > 0)
                return new ReadResult
                {
                    MustStop = true,
                    Error = L.T("Automatic updates are off because the /usage command consumed tokens.", "Actualizarea automată e oprită: comanda /usage a consumat tokeni.")
                };

            object value;
            string text = json.TryGetValue("result", out value) ? value as string : null;
            UsageSnapshot snapshot = UsageParser.Parse(text, now);
            if (snapshot != null) return new ReadResult { Snapshot = snapshot };

            string detail = FirstLine(text);
            return ReadResult.Fail(detail.Length > 0
                ? L.T("Claude Code did not report usage: ", "Claude Code nu a dat limitele: ") + detail
                : L.T("Claude Code did not report usage. Make sure you are signed in.", "Claude Code nu a dat limitele. Verifică dacă ești conectat."));
        }

        static ProcessStartInfo StartInfo(string cli)
        {
            var info = new ProcessStartInfo(cli, Arguments)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8,
                WorkingDirectory = AppDomain.CurrentDomain.BaseDirectory
            };

            // Started from a Claude session, the widget would inherit the account and settings of that session.
            var inherited = new List<string>();
            foreach (DictionaryEntry entry in info.EnvironmentVariables)
            {
                string name = (string)entry.Key;
                bool isHostVariable = name.StartsWith("claude", StringComparison.OrdinalIgnoreCase)
                    || name.StartsWith("anthropic", StringComparison.OrdinalIgnoreCase);
                if (isHostVariable && !name.Equals("CLAUDE_CONFIG_DIR", StringComparison.OrdinalIgnoreCase))
                    inherited.Add(name);
            }
            foreach (string name in inherited) info.EnvironmentVariables.Remove(name);
            info.EnvironmentVariables["DISABLE_AUTOUPDATER"] = "1";
            return info;
        }

        static string FindCli()
        {
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string native = Path.Combine(home, @".local\bin\claude.exe");
            if (File.Exists(native)) return native;

            string path = Environment.GetEnvironmentVariable("PATH") ?? "";
            foreach (string folder in path.Split(';'))
            {
                foreach (string name in new[] { "claude.exe", "claude.cmd" })
                {
                    try
                    {
                        string candidate = Path.Combine(folder.Trim().Trim('"'), name);
                        if (Path.IsPathRooted(candidate) && File.Exists(candidate)) return candidate;
                    }
                    catch (ArgumentException) { } // invalid entry in PATH
                }
            }
            return null;
        }

        static double Number(IDictionary<string, object> json, string key)
        {
            object value;
            if (!json.TryGetValue(key, out value) || value == null) return 0;
            try { return Convert.ToDouble(value, System.Globalization.CultureInfo.InvariantCulture); }
            catch (FormatException) { return 0; }
            catch (InvalidCastException) { return 0; }
        }

        static string FirstLine(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            string line = text.Trim().Split('\n')[0].Trim();
            return line.Length > 140 ? line.Substring(0, 140) + "…" : line;
        }
    }
}
