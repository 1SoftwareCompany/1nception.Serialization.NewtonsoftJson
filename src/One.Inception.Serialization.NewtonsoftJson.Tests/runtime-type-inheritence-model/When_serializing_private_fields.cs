using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Text;
using Machine.Specifications;
using Newtonsoft.Json.Linq;

namespace One.Inception.Serialization.NewtonsoftJson.Tests
{
    [Subject(typeof(JsonSerializer))]
    public class When_serializing_private_fields
    {
        static byte[] data;
        static JObject json;
        static PrivateFields restored;

        Establish context = () =>
        {
            var writer = CreateSerializer();
            var original = new PrivateFields(42, "readonly", "parent", "grandparent",
                new UndefinedInterfaceInheritance { String = "implementation" },
                new List<int> { 7, 3, 7 }, "local-only");

            data = writer.SerializeToBytes(original);
            json = JObject.Parse(Encoding.UTF8.GetString(data));
        };

        Because of_deserialization = () => restored = CreateSerializer().DeserializeFromBytes<PrivateFields>(data);

        It should_restore_the_mutable_field = () => restored.Mutable.ShouldEqual(42);
        It should_restore_the_readonly_field = () => restored.ReadonlyValue.ShouldEqual("readonly");
        It should_restore_the_private_field_on_the_parent = () => restored.ParentValue.ShouldEqual("parent");
        It should_restore_the_private_field_on_the_grandparent = () => restored.GrandparentValue.ShouldEqual("grandparent");
        It should_restore_the_concrete_interface_implementation = () =>
            restored.Nested.ShouldBeOfExactType(typeof(UndefinedInterfaceInheritance));
        It should_restore_the_interface_value = () =>
            ((UndefinedInterfaceInheritance)restored.Nested).String.ShouldEqual("implementation");
        It should_preserve_collection_order_and_duplicates = () =>
            restored.Numbers.SequenceEqual(new[] { 7, 3, 7 }).ShouldBeTrue();

        It should_use_only_the_contract_id_and_numeric_member_keys = () =>
            json.Properties().Select(p => p.Name).SequenceEqual(new[] { "$type", "1", "2", "3", "4", "5", "6" }).ShouldBeTrue();
        It should_exclude_the_unmarked_private_field_from_json = () =>
            json.ToString().Contains("local-only").ShouldBeFalse();
        It should_leave_the_unmarked_field_at_its_constructor_default = () =>
            restored.LocalState.ShouldEqual("initial");

        static JsonSerializer CreateSerializer() => new JsonSerializer(new[]
        {
            typeof(PrivateFields), typeof(Parent), typeof(Grandparent), typeof(UndefinedInterfaceInheritance)
        });

        [DataContract(Name = "e63776ad-5f4b-4bbd-866a-010cd35a6c76")]
        class Grandparent
        {
            [DataMember(Order = 1)]
            private string grandparentValue;

            protected Grandparent() { }
            protected Grandparent(string value) => grandparentValue = value;

            public string GrandparentValue => grandparentValue;
        }

        [DataContract(Name = "7424cbfa-79c2-4723-bacc-83f169994ff4")]
        class Parent : Grandparent
        {
            [DataMember(Order = 2)]
            private string parentValue;

            protected Parent() { }
            protected Parent(string value, string grandparent) : base(grandparent) => parentValue = value;

            public string ParentValue => parentValue;
        }

        [DataContract(Name = "41f84ecc-7aae-443a-b2b9-69caa38e3a9c")]
        sealed class PrivateFields : Parent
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
