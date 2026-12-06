using System;
using KoiPath.Core;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace KoiPath.Game
{
    /// <summary>
    /// SaveData as JSON with the reference's field names (<c>v, lvl, stars, r, lossRow, ...</c>), so a save reads like
    /// the prototype's localStorage value. Missing fields keep their fresh defaults (reference
    /// <c>Object.assign(fresh(), s)</c>); a save with another version is rejected.
    /// </summary>
    public static class SaveCodec
    {
        static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            ContractResolver = new DefaultContractResolver { NamingStrategy = new CamelCaseNamingStrategy { ProcessDictionaryKeys = false } },
            NullValueHandling = NullValueHandling.Ignore,
            ObjectCreationHandling = ObjectCreationHandling.Replace,
            Formatting = Formatting.None,
        };

        public static string ToJson(SaveData s) => JsonConvert.SerializeObject(s, Settings);

        public static SaveData FromJson(string json)
        {
            var s = JsonConvert.DeserializeObject<SaveData>(json, Settings);
            if (s == null || s.V != SaveData.Version) throw new FormatException("unsupported save version");
            if (s.Daily == null) s.Daily = new DailyData();
            return s;
        }

        public static bool IsValid(string json)
        {
            try { FromJson(json); return true; }
            catch (Exception) { return false; }
        }
    }

    /// <summary>Save on disk through <see cref="SafeFileStore"/> (main + .bak + .broken).</summary>
    public sealed class SaveStore
    {
        public const string FileName = "koipath-save.json";
        readonly SafeFileStore _store;

        public SaveStore(string directory) { _store = new SafeFileStore(directory, FileName); }

        public SaveData Load(out SafeFileStore.LoadResult result)
        {
            result = _store.Load(SaveCodec.IsValid);
            return result.Text != null ? SaveCodec.FromJson(result.Text) : new SaveData();
        }

        public void Save(SaveData s) => _store.Save(SaveCodec.ToJson(s));

        public void Delete() => _store.Delete();
    }
}
