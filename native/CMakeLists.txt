cmake_minimum_required(VERSION 3.20)
project(bonescan LANGUAGES CXX)

set(CMAKE_CXX_STANDARD 17)
set(CMAKE_CXX_STANDARD_REQUIRED ON)
if(NOT CMAKE_BUILD_TYPE AND NOT CMAKE_CONFIGURATION_TYPES)
  set(CMAKE_BUILD_TYPE Release)
endif()
if(MSVC)
  add_compile_options(/utf-8 /W4)
else()
  add_compile_options(-Wall -Wextra)
endif()

# 화면 프로그램(C#)에서 불러 쓸 DLL
add_library(bonescan SHARED src/steps.cpp src/pipeline.cpp)
target_include_directories(bonescan PUBLIC include)
target_compile_definitions(bonescan PRIVATE BONESCAN_EXPORTS)

add_executable(test_bonescan tests/test_bonescan.cpp)
target_link_libraries(test_bonescan PRIVATE bonescan)

enable_testing()
add_test(NAME bonescan COMMAND test_bonescan "${CMAKE_CURRENT_SOURCE_DIR}/../samples")
