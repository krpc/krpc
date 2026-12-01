#include <gtest/gtest.h>

#include <krpc.hpp>
#include <sstream>
#include <typeinfo>

#include "server_test.hpp"

namespace {

using krpc::services::TestService;

class test_remote_object : public server_test {};

TEST_F(test_remote_object, test_an_object_returned_as_its_base_keeps_its_own_class) {
  TestService::Shape shape = test_service.echo_shape(test_service.create_circle("round", 2));
  ASSERT_TRUE(krpc::is_a<TestService::Circle>(shape));
  ASSERT_TRUE(krpc::is_a<TestService::Shape>(shape));
  ASSERT_EQ(2, krpc::cast<TestService::Circle>(shape).radius());
  std::stringstream printed;
  printed << shape;
  ASSERT_EQ(0, printed.str().rfind("TestService::Circle<", 0));
}

TEST_F(test_remote_object, test_cast_to_another_class_throws) {
  TestService::Shape shape = test_service.echo_shape(test_service.create_triangle("pointy"));
  ASSERT_FALSE(krpc::is_a<TestService::Circle>(shape));
  ASSERT_THROW(krpc::cast<TestService::Circle>(shape), std::bad_cast);
}

TEST_F(test_remote_object, test_an_object_is_an_object_of_its_declared_class) {
  TestService::Circle circle = test_service.create_circle("round", 2);
  ASSERT_TRUE(krpc::is_a<TestService::Circle>(circle));
  ASSERT_TRUE(krpc::is_a<TestService::Shape>(circle));
}

TEST_F(test_remote_object, test_a_default_constructed_object_is_an_object_of_no_class) {
  TestService::Circle circle;
  ASSERT_FALSE(krpc::is_a<TestService::Circle>(circle));
  ASSERT_FALSE(krpc::is_a<TestService::Shape>(circle));
  TestService::Shape shape = krpc::cast<TestService::Shape>(circle);
  ASSERT_EQ(TestService::Shape(), shape);
}

}  // namespace
