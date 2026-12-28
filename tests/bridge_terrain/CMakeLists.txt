cmake_minimum_required(VERSION 3.16)
project(bridge_terrain C)
get_filename_component(ROOT "${CMAKE_CURRENT_SOURCE_DIR}/../.." ABSOLUTE)
add_executable(bridge_terrain_test bridge_terrain_test.c
    ${ROOT}/src/map/bridge.c
    ${ROOT}/src/map/building.c
    ${ROOT}/src/map/grid.c
    ${ROOT}/src/map/ring.c
    ${ROOT}/src/map/sprite.c
    ${ROOT}/src/map/terrain.c
    ${ROOT}/src/core/buffer.c)
target_include_directories(bridge_terrain_test PRIVATE ${ROOT}/src ${ROOT}/ext)
if(MSVC)
    target_compile_options(bridge_terrain_test PRIVATE /W3 /utf-8)
    target_compile_definitions(bridge_terrain_test PRIVATE _CRT_SECURE_NO_WARNINGS)
endif()
enable_testing()
add_test(NAME bridge_placement_and_repair COMMAND bridge_terrain_test)
