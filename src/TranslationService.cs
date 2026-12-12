using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

namespace SP2MultiplayerTranslator
{
    internal sealed class TranslationService : MonoBehaviour
    {
        private sealed class Listener
        {
            internal Func<bool> Live;
            internal Action<string> Done;
        }
        private sealed class Job
        {
            internal string Key, Language, Text;
            internal Area Priority;
            internal UnityWebRequest Request;
            internal readonly List<Listener> Listeners = new List<Listener>();
        }
        private readonly Dictionary<string, string> cache = new Dictionary<string, string>();
        private readonly Queue<string> cacheOrder = new Queue<string>();
        private readonly List<Job> jobs = new List<Job>();
        private readonly List<Job> running = new List<Job>(2);
        private float resumeAt;
        private int failures;
        private bool refreshAfterBackoff;
        internal bool CoolingDown => Time.realtimeSinceStartup < resumeAt;

        internal void Request(string language, string text, Area priority, Func<bool> live, Action<string> done)
        {
            string key = language + "\n" + text;
            if (cache.TryGetValue(key, out string value)) { done(value); return; }
            if (CoolingDown) { done(null); return; }
            var job = jobs.Find(x => x.Key == key);
            if (job == null)
            {
                if (jobs.Count >= 160)
                {
                    var discard = jobs.FindLast(x => x.Request == null && x.Priority < priority);
                    if (discard == null) { done(null); return; }
                    Finish(discard, null);
                }
                job = new Job { Key = key, Language = language, Text = text, Priority = priority };
                jobs.Add(job);
            }
            if (priority > job.Priority) job.Priority = priority;
            job.Listeners.Add(new Listener { Live = live, Done = done });
        }

        private void Update()
        {
            if (refreshAfterBackoff && !CoolingDown)
            {
                refreshAfterBackoff = false;
                Translator.Instance.Refresh(Area.Names);
                Translator.Instance.Refresh(Area.Description);
            }
            for (int i = running.Count - 1; i >= 0; i--)
            {
                var job = running[i];
                if (!job.Request.isDone) continue;
                string result = null;
                if (job.Request.result == UnityWebRequest.Result.Success)
                {
                    try { result = Parse(job.Request.downloadHandler.text); }
                    catch (Newtonsoft.Json.JsonException) { }
                }
                if (result == null)
                {
                    var status = job.Request.responseCode;
                    BackOff(status, job.Request.GetResponseHeader("Retry-After"));
                }
                else if (!CoolingDown) failures = 0;
                Finish(job, result);
            }
            if (jobs.Count == running.Count || running.Count == 2) return;
            foreach (var job in jobs.Where(j => j.Request == null).OrderByDescending(j => j.Priority).ToArray())
            {
                if (CoolingDown || !job.Listeners.Any(l => l.Live())) { Finish(job, null); continue; }
                if (running.Count >= 2) break;
                try
                {
                    string url = "https://translate.google.com/translate_a/single?client=gtx&sl=auto&dt=t&dj=1&tl="
                        + Uri.EscapeDataString(job.Language) + "&q=" + Uri.EscapeDataString(job.Text);
                    job.Request = UnityWebRequest.Get(url);
                    job.Request.timeout = 10;
                    job.Request.SendWebRequest();
                    running.Add(job);
                }
                catch (Exception)
                {
                    BackOff(0, null);
                    Finish(job, null);
                }
            }
        }

        internal static string Parse(string json)
        {
            if (!(JObject.Parse(json)["sentences"] is JArray sentences)) return null;
            var text = string.Concat(sentences.OfType<JObject>().Select(s => (string)s["trans"]));
            return string.IsNullOrWhiteSpace(text) ? null : text;
        }

        private void BackOff(long status, string header)
        {
            int delay = (status == 429 || status == 403) ? 60 : 10;
            delay = Math.Min(180, delay * (1 << Math.Min(failures++, 3)));
            if (int.TryParse(header, out int seconds)) delay = Math.Max(delay, seconds);
            else if (DateTimeOffset.TryParse(header, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var date))
                delay = Math.Max(delay, (int)(date - DateTimeOffset.UtcNow).TotalSeconds);
            resumeAt = Mathf.Max(resumeAt, Time.realtimeSinceStartup + delay);
            refreshAfterBackoff = true;
        }

        private void Finish(Job job, string result)
        {
            jobs.Remove(job);
            running.Remove(job);
            job.Request?.Dispose();
            if (result != null)
            {
                if (cacheOrder.Count == 768) cache.Remove(cacheOrder.Dequeue());
                cache[job.Key] = result;
                cacheOrder.Enqueue(job.Key);
            }
            foreach (var listener in job.Listeners)
                if (listener.Live()) listener.Done(result);
        }

        private void OnDestroy()
        {
            foreach (var job in jobs)
                if (job.Request != null) { job.Request.Abort(); job.Request.Dispose(); }
            jobs.Clear();
        }
    }
}
