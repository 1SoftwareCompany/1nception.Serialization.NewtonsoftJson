using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Text;
using Machine.Specifications;

namespace One.Inception.Serialization.NewtonsoftJson.Tests
{
    using static PrivateFieldFixture;

    [Subject(typeof(JsonSerializer))]
    public class When_serializing_private_fields
    {
        static string text;
        static byte[] bytes;

        Because of_serialization = () =>
        {
            var writer = CreateSerializer();
            var original = CreateOriginal();
            text = writer.SerializeToString(original);
            bytes = writer.SerializeToBytes(original);
        };

        It should_write_the_expected_json_string = () => text.ShouldEqual(ExpectedJson);
        It should_write_the_expected_utf8_json = () => bytes.SequenceEqual(Encoding.UTF8.GetBytes(ExpectedJson)).ShouldBeTrue();
        It should_exclude_the_unmarked_private_field_from_json = () => text.Contains("local-only").ShouldBeFalse();
    }

    [Subject(typeof(JsonSerializer))]
    public class When_deserializing_private_fields_from_explicit_json
    {
        const string InputJson = """
            {
                "$type": "41f84ecc-7aae-443a-b2b9-69caa38e3a9c",
                "1": "ancestor",
                "2": "base",
                "3": 81,
                "4": "immutable",
                "5": {
                    "$type": "1270ddf4-e985-4f21-b31e-3c9650d8b47d",
                    "1": "nested value",
                    "2": 23,
                    "3": "2024-04-15T08:30:00Z",
                    "4": null
                },
                "6": [9, 2, 9]
            }
            """;

        static PrivateFields expected;
        static PrivateFields actual;

        Establish context = () =>
        {
            expected = new PrivateFields(81, "immutable", "base", "ancestor",
                new UndefinedInterfaceInheritance
                {
                    String = "nested value",
                    Int = 23,
                    Date = new DateTime(2024, 4, 15, 8, 30, 0, DateTimeKind.Utc),
                    Nested = null
                },
                new List<int> { 9, 2, 9 }, "initial");
        };

        Because of_deserialization = () =>
            actual = CreateSerializer().DeserializeFromBytes<PrivateFields>(Encoding.UTF8.GetBytes(InputJson));

        It should_restore_the_object = () => actual.ShouldNotBeNull();
        It should_restore_the_mutable_field = () => actual.Mutable.ShouldEqual(expected.Mutable);
        It should_restore_the_readonly_field = () => actual.ReadonlyValue.ShouldEqual(expected.ReadonlyValue);
        It should_restore_the_private_field_on_the_parent = () => actual.ParentValue.ShouldEqual(expected.ParentValue);
        It should_restore_the_private_field_on_the_grandparent = () =>
            actual.GrandparentValue.ShouldEqual(expected.GrandparentValue);
        It should_restore_the_concrete_interface_implementation = () =>
            actual.Nested.ShouldBeOfExactType(expected.Nested.GetType());
        It should_restore_the_interface_value = () => ActualNested.String.ShouldEqual(ExpectedNested.String);
        It should_restore_the_nested_number = () => ActualNested.Int.ShouldEqual(ExpectedNested.Int);
        It should_restore_the_nested_utc_timestamp = () =>
        {
            ActualNested.Date.ShouldEqual(ExpectedNested.Date);
            ActualNested.Date.Kind.ShouldEqual(ExpectedNested.Date.Kind);
        };
        It should_restore_the_nested_null = () => ActualNested.Nested.ShouldEqual(ExpectedNested.Nested);
        It should_preserve_collection_order_and_duplicates = () =>
            actual.Numbers.SequenceEqual(expected.Numbers).ShouldBeTrue();
        It should_leave_the_unmarked_field_at_its_constructor_default = () =>
            actual.LocalState.ShouldEqual(expected.LocalState);

        static UndefinedInterfaceInheritance ActualNested => (UndefinedInterfaceInheritance)actual.Nested;
        static UndefinedInterfaceInheritance ExpectedNested => (UndefinedInterfaceInheritance)expected.Nested;
    }

    static class PrivateFieldFixture
    {
        // Keep the wire contract independent of the model attributes and both serializer methods.
        internal const string ExpectedJson =
            "{\"$type\":\"41f84ecc-7aae-443a-b2b9-69caa38e3a9c\"," +
            "\"1\":\"grandparent\",\"2\":\"parent\",\"3\":42,\"4\":\"readonly\"," +
            "\"5\":{\"$type\":\"1270ddf4-e985-4f21-b31e-3c9650d8b47d\"," +
            "\"1\":\"implementation\",\"2\":17,\"3\":\"2025-06-12T14:30:00Z\",\"4\":null}," +
            "\"6\":[7,3,7]}";

        internal static PrivateFields CreateOriginal() => new PrivateFields(
            42, "readonly", "parent", "grandparent",
            new UndefinedInterfaceInheritance
            {
                String = "implementation",
                Int = 17,
                Date = new DateTime(2025, 6, 12, 14, 30, 0, DateTimeKind.Utc)
            },
            new List<int> { 7, 3, 7 }, "local-only");

        internal static JsonSerializer CreateSerializer() => new JsonSerializer(new[]
        {
            typeof(PrivateFields), typeof(Parent), typeof(Grandparent), typeof(UndefinedInterfaceInheritance)
        });

        [DataContract(Name = "e63776ad-5f4b-4bbd-866a-010cd35a6c76")]
        internal class Grandparent
        {
            [DataMember(Order = 1)]
            private string grandparentValue;

            protected Grandparent() { }
            protected Grandparent(string value) => grandparentValue = value;

            public string GrandparentValue => grandparentValue;
        }

        [DataContract(Name = "7424cbfa-79c2-4723-bacc-83f169994ff4")]
        internal class Parent : Grandparent
        {
            [DataMember(Order = 2)]
            private string parentValue;

            protected Parent() { }
            protected Parent(string value, string grandparent) : base(grandparent) => parentValue = value;

            public string ParentValue => parentValue;
        }

        [DataContract(Name = "41f84ecc-7aae-443a-b2b9-69caa38e3a9c")]
        internal sealed class PrivateFields : Parent
        {
            [DataMember(Order = 3)]
            private int mutable;

            [DataMember(Order = 4)]
            private readonly string readonlyValue;

            [DataMember(Order = 5)]
            private IUndefinedInterface nested;

            [DataMember(Order = 6)]
            private List<int> numbers;

            private string localState = "initial";

            private PrivateFields() { }

            public PrivateFields(int mutable, string readonlyValue, string parent, string grandparent,
                IUndefinedInterface nested, List<int> numbers, string localState) : base(parent, grandparent)
            {
                this.mutable = mutable;
                this.readonlyValue = readonlyValue;
                this.nested = nested;
                this.numbers = numbers;
                this.localState = localState;
            }

            public int Mutable => mutable;
            public string ReadonlyValue => readonlyValue;
            public IUndefinedInterface Nested => nested;
            public List<int> Numbers => numbers;
            public string LocalState => localState;
        }
    }
}
