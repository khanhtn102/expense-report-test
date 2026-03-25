using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace Expense.Shared
{
    public static class Extensions
    {
        private static readonly JsonSerializerSettings _jsonSerializerSettings = new JsonSerializerSettings
        {
            ContractResolver = new CamelCasePropertyNamesContractResolver(),
            TypeNameHandling = TypeNameHandling.All,
            NullValueHandling = NullValueHandling.Ignore
        };

        public static bool IsNullOrEmpty<T>(this IEnumerable<T> collection)
        {
            return collection == null || !collection.Any();
        }

        public static string GetJson(this object obj)
        {
            return JsonConvert.SerializeObject(obj, _jsonSerializerSettings);
        }

        public static TObject? GetObject<TObject>(this string json)
        {
            return JsonConvert.DeserializeObject<TObject>(json, _jsonSerializerSettings);
        }
    }
}
