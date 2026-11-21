using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HeartOfTheRain.App.Profile;
using UnityEngine;

namespace HeartOfTheRain.App.Advertising {
    // Native completion is recorded separately from the Unity profile, which
    // can only be read or updated by the game's main-thread transaction code.
    public sealed class LocalRewardedInbox {
        const int MaximumRecordBytes = 200;
        const string Suffix = ".reward";
        readonly string root;

        public LocalRewardedInbox(string directory) {
            root = Path.GetFullPath(directory);
        }

        internal static LocalRewardedInbox OpenAndroid() {
#if UNITY_ANDROID && !UNITY_EDITOR
            using(var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using(var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using(var directory = activity.Call<AndroidJavaObject>("getFilesDir"))
                return new LocalRewardedInbox(Path.Combine(directory.Call<string>("getAbsolutePath"), "earned-rewarded-ads"));
#else
            return null;
#endif
        }

        static bool Id(string value) =>
            Guid.TryParseExact(value, "N", out _);

        static bool Hash(string value) =>
            value != null && value.Length == 64 &&
            value.All(c => (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'));

        string ProfileDirectory(string owner) {
            if(!Id(owner)) throw new ArgumentException("Invalid reward profile");
            return Path.Combine(root, owner);
        }

        public EarnedReward PrepareCoins(string owner, string operation) =>
            Prepare(owner, operation, "", "");

        public EarnedReward PrepareContinue(string owner, string operation, string attempt, string beforeHash) {
            if(!Id(attempt) || !Hash(beforeHash)) throw new ArgumentException("Invalid reward checkpoint");
            return Prepare(owner, operation, attempt, beforeHash);
        }

        EarnedReward Prepare(string owner, string operation, string attempt, string beforeHash) {
            if(!Id(operation)) throw new ArgumentException("Invalid reward operation");
            return new EarnedReward(Path.Combine(ProfileDirectory(owner), operation + Suffix),
                owner, operation, attempt, beforeHash);
        }

        IEnumerable<EarnedReward> Read(string owner) {
            string directory = ProfileDirectory(owner);
            if(!Directory.Exists(directory)) yield break;
            foreach(string path in Directory.EnumerateFiles(directory, "*" + Suffix)) {
                // Atomic rename exposes a complete record. A concurrent
                // acknowledgement can remove it before this reader opens it.
                EarnedReward entry;
                try {
                    using(var stream = File.OpenRead(path)) {
                        if(stream.Length > MaximumRecordBytes) continue;
                        using(var reader = new StreamReader(stream, Encoding.ASCII, false))
                            entry = Parse(path, owner, reader.ReadToEnd());
                    }
                } catch(FileNotFoundException) {
                    continue;
                }
                if(entry != null) yield return entry;
            }
        }

        static EarnedReward Parse(string path, string owner, string contents) {
            var fields = contents.Split('\n');
            if(fields.Length != 5 || fields[0] != "1" || fields[1] != owner ||
               !Id(fields[2]) || Path.GetFileName(path) != fields[2] + Suffix) return null;
            bool coins = fields[3] == "" && fields[4] == "";
            if(!coins && (!Id(fields[3]) || !Hash(fields[4]))) return null;
            return new EarnedReward(path, owner, fields[2], fields[3], fields[4]);
        }

        public bool RecoverCoins(ProfileService service, string owner, DateTimeOffset now) {
            bool granted = false;
            foreach(var entry in Read(owner)) {
                if(entry.Attempt != "") continue;
                granted |= LocalRewardedPolicy143.Claim(service, entry.Operation, now, owner);
                entry.Acknowledge();
            }
            return granted;
        }

        public void RecoverContinue(DevelopmentContinueService service, string owner, string attempt) {
            foreach(var entry in Read(owner)) {
                if(entry.Attempt != attempt) continue;
                service.RecoverRewarded(owner, attempt, entry.Operation, entry.BeforeHash);
                entry.Acknowledge();
            }
        }

        public sealed class EarnedReward {
            internal readonly string Owner, Operation, Attempt, BeforeHash;
            readonly string path;
            readonly byte[] payload;
            readonly object gate = new object();
            bool acknowledged;

            internal EarnedReward(string path, string profile, string operation, string attempt, string beforeHash) {
                this.path = path;
                Owner = profile;
                Operation = operation;
                Attempt = attempt;
                BeforeHash = beforeHash;
                payload = Encoding.ASCII.GetBytes(string.Join("\n", "1", profile, operation, attempt, beforeHash));
            }

            // This is the only method called from Android's callback thread.
            public void Capture() {
                lock(gate) {
                    if(acknowledged || File.Exists(path)) return;
                    string directory = Path.GetDirectoryName(path);
                    Directory.CreateDirectory(directory);
                    string temporary = Path.Combine(directory, Guid.NewGuid().ToString("N") + ".tmp");
                    try {
                        using(var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None)) {
                            stream.Write(payload, 0, payload.Length);
                            stream.Flush(true);
                        }
                        File.Move(temporary, path);
                    } finally {
                        File.Delete(temporary);
                    }
                }
            }

            public void Acknowledge() {
                lock(gate) {
                    // A failed cleanup leaves a receipt that can be deduplicated
                    // on the next startup. It cannot undo the durable grant.
                    try {
                        File.Delete(path);
                        acknowledged = true;
                    } catch(IOException) {
                    } catch(UnauthorizedAccessException) {
                    }
                }
            }
        }
    }
}
