//! A use of each member the deprecation conformance tests name, one per line. It is only
//! compiled, for the warnings the build records. See tools/build/deprecation_signals.py.
#![allow(dead_code, path_statements, unused_must_use, unused_variables)]

use krpc::Connection;
use test_services::deprecated_service::{self, DeprecatedService}; // setup
use test_services::test_service::{self, DeprecatedClass, TestService}; // setup

pub fn uses(
    client: &Connection,
    test_service: &TestService,
    deprecated_service: &DeprecatedService, // setup
    deprecated_class: &DeprecatedClass,     // setup
    deprecated_struct: &test_service::DeprecatedStruct, // setup
    partly_deprecated_struct: &test_service::PartlyDeprecatedStruct,
    test_struct: &test_service::TestStruct,
    service_struct: &deprecated_service::ServiceStruct, // setup
) {
    test_service.deprecated_procedure(1.0); // use: TestService.DeprecatedProcedure
    test_service.deprecated_property(); // use: TestService.DeprecatedProperty
    test_service.set_deprecated_property("value"); // use: TestService.DeprecatedProperty:set
    test_service.deprecated_setter_property(); // use: TestService.DeprecatedSetterProperty
    test_service.set_deprecated_setter_property(1); // use: TestService.DeprecatedSetterProperty:set
    test_service.set_deprecated_accessors_property(1); // use: TestService.DeprecatedAccessorsProperty:set
    size_of::<DeprecatedClass>(); // use: TestService.DeprecatedClass
    deprecated_class.deprecated_method(); // use: TestService.DeprecatedClass.DeprecatedMethod
    deprecated_class.inherited_method(); // use: TestService.DeprecatedClass.InheritedMethod
    DeprecatedClass::inherited_static_method(client); // use: TestService.DeprecatedClass.InheritedStaticMethod
    deprecated_class.inherited_property(); // use: TestService.DeprecatedClass.InheritedProperty
    size_of::<test_service::DeprecatedEnum>(); // use: TestService.DeprecatedEnum
    test_service::DeprecatedEnum::ValueA; // use: TestService.DeprecatedEnum.ValueA
    test_service::PartlyDeprecatedEnum::ValueA; // use: TestService.PartlyDeprecatedEnum.ValueA
    test_service::PartlyDeprecatedEnum::ValueB; // use: TestService.PartlyDeprecatedEnum.ValueB
    size_of::<test_service::DeprecatedStruct>(); // use: TestService.DeprecatedStruct
    deprecated_struct.value; // use: TestService.DeprecatedStruct.Value
    partly_deprecated_struct.value; // use: TestService.PartlyDeprecatedStruct.Value
    partly_deprecated_struct.old_value; // use: TestService.PartlyDeprecatedStruct.OldValue
    size_of::<test_service::DeprecatedError>(); // use: TestService.DeprecatedException
    test_service.deprecated_procedure_call(1.0).stream(); // use: TestService.DeprecatedProcedure:stream
    test_service.deprecated_procedure_call(1.0); // use: TestService.DeprecatedProcedure:call
    test_service.deprecated_property_call().stream(); // use: TestService.DeprecatedProperty:stream
    test_service.deprecated_property_call(); // use: TestService.DeprecatedProperty:call
    deprecated_class.deprecated_method_call().stream(); // use: TestService.DeprecatedClass.DeprecatedMethod:stream
    deprecated_class.deprecated_method_call(); // use: TestService.DeprecatedClass.DeprecatedMethod:call
    TestService::deprecated_procedure_call_template(); // use: TestService.DeprecatedProcedure:template
    TestService::deprecated_property_call_template(); // use: TestService.DeprecatedProperty:template
    DeprecatedClass::deprecated_method_call_template(); // use: TestService.DeprecatedClass.DeprecatedMethod:template
    size_of::<DeprecatedService>(); // use: DeprecatedService
    deprecated_service.procedure(); // use: DeprecatedService.Procedure
    deprecated_service.property(); // use: DeprecatedService.Property
    size_of::<deprecated_service::ServiceClass>(); // use: DeprecatedService.ServiceClass
    deprecated_service::ServiceClass::static_method(client); // use: DeprecatedService.ServiceClass.StaticMethod
    deprecated_service::ReasonedClass::static_method(client); // use: DeprecatedService.ReasonedClass.StaticMethod
    size_of::<deprecated_service::ServiceEnum>(); // use: DeprecatedService.ServiceEnum
    deprecated_service::ServiceEnum::Value; // use: DeprecatedService.ServiceEnum.Value
    size_of::<deprecated_service::ServiceStruct>(); // use: DeprecatedService.ServiceStruct
    service_struct.field; // use: DeprecatedService.ServiceStruct.Field
    size_of::<deprecated_service::ServiceError>(); // use: DeprecatedService.ServiceException
    size_of::<TestService>(); // use: TestService
    test_service.float_to_string(1.0); // use: TestService.FloatToString
    test_service.float_to_string_call(1.0).stream(); // use: TestService.FloatToString:stream
    test_service.float_to_string_call(1.0); // use: TestService.FloatToString:call
    TestService::float_to_string_call_template(); // use: TestService.FloatToString:template
    test_service.string_property(); // use: TestService.StringProperty
    test_service.set_string_property("value"); // use: TestService.StringProperty:set
    size_of::<test_service::TestClass>(); // use: TestService.TestClass
    size_of::<test_service::TestEnum>(); // use: TestService.TestEnum
    test_service::TestEnum::ValueA; // use: TestService.TestEnum.ValueA
    size_of::<test_service::TestStruct>(); // use: TestService.TestStruct
    test_struct.int_field; // use: TestService.TestStruct.IntField
    size_of::<test_service::CustomError>(); // use: TestService.CustomException
}
