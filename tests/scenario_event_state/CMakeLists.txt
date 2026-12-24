cmake_minimum_required(VERSION 3.16)
project(scenario_event_state C)
get_filename_component(ROOT "${CMAKE_CURRENT_SOURCE_DIR}/../.." ABSOLUTE)
add_executable(event_state_test event_state_test.c
    ${ROOT}/src/scenario/event/controller.c
    ${ROOT}/src/core/array.c
    ${ROOT}/src/core/buffer.c
    ${ROOT}/src/core/string.c)
target_include_directories(event_state_test PRIVATE ${ROOT}/src ${ROOT}/ext)
if(MSVC)
    target_compile_options(event_state_test PRIVATE /W3 /utf-8)
    target_compile_definitions(event_state_test PRIVATE _CRT_SECURE_NO_WARNINGS)
endif()
enable_testing()
add_test(NAME scenario_event_arrays COMMAND event_state_test)
