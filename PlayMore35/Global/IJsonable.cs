using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace PlayMore35 {
    public interface IJsonable {
        JToken ToJson();
    }

    public static class JObjectExtensions {
        public static void AddList(this JObject json, string keyName, List<string> list) {
            if (list.Any()) {
                json.Add(keyName, new JArray(list));
            }
        }

        public static void AddList<T>(this JObject json, string keyName, List<T> list) where T : IJsonable {
            if (list.Any()) {
                json.Add(keyName, new JArray(list.Select(x => x.ToJson())));
            }
        }

        public static void ReadJson(this List<string> list, string keyName, JObject json) {
            if (json[keyName] is JArray arr) {
                foreach (JToken token in arr) {
                    string? value = (string?)token;
                    if (value != null) {
                        list.Add(value);
                    }
                }
            }
        }

        public static string GetRequiredString(this JObject json, string keyName) {
            string? value = json.GetOptionalString(keyName);
            if (value == null) {
                throw new InvalidDataException($"Missing required string property '{keyName}'.");
            }
            return value;
        }

        public static string? GetOptionalString(this JObject json, string keyName) {
            JToken? token = json[keyName];
            if (token == null || token.Type == JTokenType.Null) {
                return null;
            }
            return (string?)token;
        }

        public static JObject GetRequiredObject(this JObject json, string keyName) {
            if (json[keyName] is JObject obj) {
                return obj;
            }
            throw new InvalidDataException($"Missing required object property '{keyName}'.");
        }

        public static JObject? GetOptionalObject(this JObject json, string keyName) {
            return json[keyName] as JObject;
        }

        public static JArray GetRequiredArray(this JObject json, string keyName) {
            if (json[keyName] is JArray arr) {
                return arr;
            }
            throw new InvalidDataException($"Missing required array property '{keyName}'.");
        }

        public static JArray? GetOptionalArray(this JObject json, string keyName) {
            return json[keyName] as JArray;
        }

        public static string GetRequiredStringValue(this JToken token, string context) {
            string? value = token.Type == JTokenType.Null ? null : (string?)token;
            if (value == null) {
                throw new InvalidDataException($"Missing required string value for '{context}'.");
            }
            return value;
        }
    }
}
