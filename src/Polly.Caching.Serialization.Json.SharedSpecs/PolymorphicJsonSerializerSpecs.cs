using FluentAssertions;
using Xunit;
using Polly.Caching.Serialization.Json;

namespace Polly.Specs.Caching.Serialization.Json
{
    public class PolymorphicJsonSerializerSpecs
    {
        [Fact]
        public void Should_roundtrip_derived_type_preserving_concrete_type_and_values()
        {
            PolymorphicJsonSerializer<BaseShape> serializer = new PolymorphicJsonSerializer<BaseShape>();

            BaseShape original = new Circle() { Name = "round", Radius = 3 };

            BaseShape deserialized = serializer.Deserialize(serializer.Serialize(original));

            deserialized.Should().BeOfType<Circle>();
            deserialized.Name.Should().Be("round");
            ((Circle)deserialized).Radius.Should().Be(3);
        }

        [Fact]
        public void Should_roundtrip_null()
        {
            PolymorphicJsonSerializer<BaseShape> serializer = new PolymorphicJsonSerializer<BaseShape>();

            serializer.Deserialize(serializer.Serialize(null)).Should().BeNull();
        }

        public class BaseShape
        {
            public string Name { get; set; }
        }

        public class Circle : BaseShape
        {
            public int Radius { get; set; }
        }
    }
}
