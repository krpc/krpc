// Package deprecations has a use of each member the deprecation conformance tests name, one per
// line. It is only type-checked, for the deprecation reports the build records. See
// tools/build/go/deprecations.
package deprecations

import (
	"context"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/conformanceservice"
	"github.com/krpc/krpc-go/deprecatedservice"
	"github.com/krpc/krpc-go/testservice"
)

func uses(
	ctx context.Context,
	conn *krpc.Connection,
	test *testservice.Service,
	service *deprecatedservice.Service, // setup
	class testservice.DeprecatedClass, // setup
	deprecatedStruct testservice.DeprecatedStruct, // setup
	partlyDeprecatedStruct testservice.PartlyDeprecatedStruct,
	serviceStruct deprecatedservice.ServiceStruct, // setup
	testStruct testservice.TestStruct,
	rectangle conformanceservice.Rectangle, // setup
) {
	test.DeprecatedProcedure(ctx, 1)                            // use: TestService.DeprecatedProcedure
	test.DeprecatedProperty(ctx)                                // use: TestService.DeprecatedProperty
	test.SetDeprecatedProperty(ctx, "value")                    // use: TestService.DeprecatedProperty:set
	test.DeprecatedSetterProperty(ctx)                          // use: TestService.DeprecatedSetterProperty
	test.SetDeprecatedSetterProperty(ctx, 1)                    // use: TestService.DeprecatedSetterProperty:set
	test.SetDeprecatedAccessorsProperty(ctx, 1)                 // use: TestService.DeprecatedAccessorsProperty:set
	var _ testservice.DeprecatedClass                           // use: TestService.DeprecatedClass
	class.DeprecatedMethod(ctx)                                 // use: TestService.DeprecatedClass.DeprecatedMethod
	class.InheritedMethod(ctx)                                  // use: TestService.DeprecatedClass.InheritedMethod
	testservice.DeprecatedClassInheritedStaticMethod(ctx, conn) // use: TestService.DeprecatedClass.InheritedStaticMethod
	class.InheritedProperty(ctx)                                // use: TestService.DeprecatedClass.InheritedProperty
	rectangle.Name(ctx)                                         // use: ConformanceService.Rectangle.Name
	var _ testservice.DeprecatedEnum                            // use: TestService.DeprecatedEnum
	_ = testservice.DeprecatedEnumValueA                        // use: TestService.DeprecatedEnum.ValueA
	_ = testservice.PartlyDeprecatedEnumValueA                  // use: TestService.PartlyDeprecatedEnum.ValueA
	_ = testservice.PartlyDeprecatedEnumValueB                  // use: TestService.PartlyDeprecatedEnum.ValueB
	var _ testservice.DeprecatedStruct                          // use: TestService.DeprecatedStruct
	_ = deprecatedStruct.Value                                  // use: TestService.DeprecatedStruct.Value
	_ = partlyDeprecatedStruct.Value                            // use: TestService.PartlyDeprecatedStruct.Value
	_ = partlyDeprecatedStruct.OldValue                         // use: TestService.PartlyDeprecatedStruct.OldValue
	var _ testservice.DeprecatedError                           // use: TestService.DeprecatedException
	krpc.AddStream(ctx, test.DeprecatedProcedureCall(1))        // use: TestService.DeprecatedProcedure:stream
	test.DeprecatedProcedureCall(1)                             // use: TestService.DeprecatedProcedure:call
	testservice.DeprecatedProcedureCallTemplate()               // use: TestService.DeprecatedProcedure:template
	krpc.AddStream(ctx, test.DeprecatedPropertyCall())          // use: TestService.DeprecatedProperty:stream
	test.DeprecatedPropertyCall()                               // use: TestService.DeprecatedProperty:call
	testservice.DeprecatedPropertyCallTemplate()                // use: TestService.DeprecatedProperty:template
	krpc.AddStream(ctx, class.DeprecatedMethodCall())           // use: TestService.DeprecatedClass.DeprecatedMethod:stream
	class.DeprecatedMethodCall()                                // use: TestService.DeprecatedClass.DeprecatedMethod:call
	testservice.DeprecatedClassDeprecatedMethodCallTemplate()   // use: TestService.DeprecatedClass.DeprecatedMethod:template
	deprecatedservice.New(conn)                                 // use: DeprecatedService
	service.Procedure(ctx)                                      // use: DeprecatedService.Procedure
	service.Property(ctx)                                       // use: DeprecatedService.Property
	var _ deprecatedservice.ServiceClass                        // use: DeprecatedService.ServiceClass
	deprecatedservice.ServiceClassStaticMethod(ctx, conn)       // use: DeprecatedService.ServiceClass.StaticMethod
	deprecatedservice.ReasonedClassStaticMethod(ctx, conn)      // use: DeprecatedService.ReasonedClass.StaticMethod
	var _ deprecatedservice.ServiceEnum                         // use: DeprecatedService.ServiceEnum
	_ = deprecatedservice.ServiceEnumValue                      // use: DeprecatedService.ServiceEnum.Value
	var _ deprecatedservice.ServiceStruct                       // use: DeprecatedService.ServiceStruct
	_ = serviceStruct.Field                                     // use: DeprecatedService.ServiceStruct.Field
	var _ deprecatedservice.ServiceError                        // use: DeprecatedService.ServiceException
	testservice.New(conn)                                       // use: TestService
	test.FloatToString(ctx, 1)                                  // use: TestService.FloatToString
	krpc.AddStream(ctx, test.FloatToStringCall(1))              // use: TestService.FloatToString:stream
	test.FloatToStringCall(1)                                   // use: TestService.FloatToString:call
	testservice.FloatToStringCallTemplate()                     // use: TestService.FloatToString:template
	test.StringProperty(ctx)                                    // use: TestService.StringProperty
	test.SetStringProperty(ctx, "value")                        // use: TestService.StringProperty:set
	var _ testservice.TestClass                                 // use: TestService.TestClass
	var _ testservice.TestEnum                                  // use: TestService.TestEnum
	_ = testservice.TestEnumValueA                              // use: TestService.TestEnum.ValueA
	var _ testservice.TestStruct                                // use: TestService.TestStruct
	_ = testStruct.IntField                                     // use: TestService.TestStruct.IntField
	var _ testservice.CustomError                               // use: TestService.CustomException
}
