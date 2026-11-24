using System;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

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
                TypeNameHandling = TypeNameHandling.All,
                SerializationBinder = new AllowedTypesBinder(typeof(TResult))
            };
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
        /// Restricts the types that may be instantiated from the json to those assignable to the
        /// expected type, or defined in the same assembly as the expected type.
        /// </summary>
        private sealed class AllowedTypesBinder : DefaultSerializationBinder
        {
            private readonly Type _expectedType;

            public AllowedTypesBinder(Type expectedType)
            {
                _expectedType = expectedType;
            }

            public override Type BindToType(string assemblyName, string typeName)
            {
                Type type = base.BindToType(assemblyName, typeName);
                if (type != null && !_expectedType.GetTypeInfo().IsAssignableFrom(type.GetTypeInfo()) && type.GetTypeInfo().Assembly != _expectedType.GetTypeInfo().Assembly)
                {
                    throw new JsonSerializationException($"Type '{typeName}' is not allowed for deserialization.");
                }
                return type;
            }
        }
    }
}
