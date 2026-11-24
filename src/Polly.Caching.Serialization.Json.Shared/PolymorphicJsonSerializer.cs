using System;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Polly.Caching.Serialization.Json
{
    /// <summary>
    /// A serializer for serializing items of type <typeparamref name="TResult"/> to JSON, for the Polly <see cref="CachePolicy"/>, which preserves the concrete type of polymorphic values.
    /// </summary>
    /// <typeparam name="TResult"/>
    public class PolymorphicJsonSerializer<TResult> : ICacheItemSerializer<TResult, string>
    {
        /// <summary>
        /// Deserializes the passed json-serialization of an object, to type <typeparamref name="TResult"/>, restoring the concrete type recorded in the json.
        /// </summary>
        /// <param name="objectToDeserialize">The object to deserialize</param>
        /// <returns>The deserialized object</returns>
        public TResult Deserialize(string objectToDeserialize)
        {
            JsonSerializerSettings settings = new JsonSerializerSettings
            {
                TypeNameHandling = TypeNameHandling.None
            };
            settings.Converters.Add(new KnownTypesConverter(typeof(TResult)));
            return JsonConvert.DeserializeObject<TResult>(objectToDeserialize, settings);
        }

        /// <summary>
        /// Serializes the specified object to JSON, recording the concrete type of the object and of its members.
        /// </summary>
        /// <param name="objectToSerialize">The object to serialize</param>
        /// <returns>The serialized object</returns>
        public string Serialize(TResult objectToSerialize)
        {
            JsonSerializerSettings settings = new JsonSerializerSettings
            {
                TypeNameHandling = TypeNameHandling.All
            };
            return JsonConvert.SerializeObject(objectToSerialize, settings);
        }

        /// <summary>
        /// Restores the concrete type recorded in the json by matching its name against the types of the
        /// expected type's assembly that are assignable to it; no type is ever loaded by name from the json.
        /// </summary>
        private sealed class KnownTypesConverter : JsonConverter
        {
            private readonly Type _expectedType;

            public KnownTypesConverter(Type expectedType)
            {
                _expectedType = expectedType;
            }

            public override bool CanWrite
            {
                get { return false; }
            }

            public override bool CanConvert(Type objectType)
            {
                return objectType == _expectedType;
            }

            public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
            {
                if (reader.TokenType == JsonToken.Null)
                {
                    return null;
                }

                JObject json = JObject.Load(reader);
                JToken typeToken = json["$type"];
                json.Remove("$type");

                Type target = _expectedType;
                if (typeToken != null)
                {
                    string recorded = ((string)typeToken ?? string.Empty).Split(',')[0].Trim();
                    target = null;
                    foreach (TypeInfo candidate in _expectedType.GetTypeInfo().Assembly.DefinedTypes)
                    {
                        if (candidate.FullName == recorded && _expectedType.GetTypeInfo().IsAssignableFrom(candidate))
                        {
                            target = candidate.AsType();
                            break;
                        }
                    }

                    if (target == null)
                    {
                        throw new JsonSerializationException("Type '" + recorded + "' is not allowed for deserialization.");
                    }
                }

                JsonSerializer inner = JsonSerializer.Create(new JsonSerializerSettings { TypeNameHandling = TypeNameHandling.None });
                return json.ToObject(target, inner);
            }

            public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
            {
                throw new NotSupportedException();
            }
        }
    }
}
