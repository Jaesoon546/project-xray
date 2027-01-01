cmake_minimum_required(VERSION 3.20)
project(bmd_core LANGUAGES CXX)

set(CMAKE_CXX_STANDARD 17)
set(CMAKE_CXX_STANDARD_REQUIRED ON)
if(MSVC)
  add_compile_options(/utf-8 /W4)
else()
  add_compile_options(-Wall -Wextra)
endif()

# 화면 프로그램(C#)에서 불러 쓸 DLL
add_library(bmd_core SHARED src/bmd_core.cpp)
target_include_directories(bmd_core PUBLIC include)
target_compile_definitions(bmd_core PRIVATE BMD_EXPORTS)

add_executable(warmup warmup/warmup.cpp)

add_executable(test_bmd_core tests/test_bmd_core.cpp)
target_link_libraries(test_bmd_core PRIVATE bmd_core)
get_filename_component(DATA_DIR "${CMAKE_CURRENT_SOURCE_DIR}/../data" ABSOLUTE CACHE)
target_compile_definitions(test_bmd_core PRIVATE DATA_DIR="${DATA_DIR}")

enable_testing()
add_test(NAME warmup COMMAND warmup)
add_test(NAME bmd_core COMMAND test_bmd_core)
