#include "building/building.h"
#include "building/properties.h"
#include "city/map.h"
#include "city/view.h"
#include "core/calc.h"
#include "core/config.h"
#include "core/image.h"
#include "game/undo.h"
#include "map/bridge.h"
#include "map/building.h"
#include "map/figure.h"
#include "map/property.h"
#include "map/routing.h"
#include "map/routing_terrain.h"
#include "map/sprite.h"
#include "map/terrain.h"
#include "map/tiles.h"

#include <stdio.h>
#include <stdlib.h>

#define CHECK(test) do { if (!(test)) { fprintf(stderr, "Failed at line %d: %s\n", __LINE__, #test); exit(1); } } while (0)

static building buildings[4];
static int count;

int building_count(void) { return count; }
building *building_get(unsigned int id) { CHECK(id < (unsigned int) count); return &buildings[id]; }
building *building_create(building_type type, int x, int y)
{
    CHECK(count < 4);
    building *b = &buildings[count];
    b->id = count++;
    b->state = BUILDING_STATE_IN_USE;
    b->type = type;
    b->x = x;
    b->y = y;
    b->grid_offset = map_grid_offset(x, y);
    return b;
}

int city_view_orientation(void) { return 0; }
void map_routing_update_land(void) {}
void map_routing_update_water(void) {}
void map_tiles_update_region_water(int x1, int y1, int x2, int y2) {}

// These services are unrelated to bridge placement and save repair.
building *building_first_of_type(building_type type) { abort(); }
void building_delete(building *b) { abort(); }
int building_is_fort(building_type type) { abort(); }
const building_properties *building_properties_for_type(building_type type) { abort(); }
int32_t calc_bound(int32_t value, int32_t min, int32_t max) { abort(); }
const map_tile *city_map_entry_flag(void) { abort(); }
const map_tile *city_map_exit_flag(void) { abort(); }
int config_get(config_key key) { abort(); }
void game_undo_disable(void) { abort(); }
int image_group(int group) { abort(); }
int map_has_figure_category_at(int offset, figure_category category) { abort(); }
void map_kill_figures_category_at(int offset, figure_category category) { abort(); }
void map_property_clear_multi_tile_xy(int offset) { abort(); }
void map_property_mark_deleted(int offset) { abort(); }
int map_routing_distance(int offset) { abort(); }
void map_tiles_update_region_empty_land(int x1, int y1, int x2, int y2) { abort(); }

static void prepare_river(int width)
{
    count = 1; // ID zero means no building.
    map_grid_init(8, 8, GRID_SIZE + 1, GRID_SIZE - 8);
    map_terrain_clear();
    map_building_clear();
    map_sprite_clear();
    for (int y = 0; y < 8; y++) {
        for (int x = 2; x < 2 + width; x++) {
            map_terrain_set(map_grid_offset(x, y), TERRAIN_WATER);
        }
    }
}

static void check_tile(int offset, int terrain, unsigned int id, int sprite)
{
    CHECK(map_terrain_get(offset) == terrain);
    CHECK(map_building_at(offset) == id);
    CHECK(map_sprite_bridge_at(offset) == sprite);
}

static void reject_stale_preview(void)
{
    prepare_river(3);
    grid_slice blocked = { 0 };
    int length, direction;
    CHECK(map_bridge_calculate_length_direction(2, 3, &length, &direction, &blocked) == map_grid_offset(4, 3));
    CHECK(length == 3);
    // Reusing the preview from the bank would put the last ramp on dry land.
    CHECK(map_bridge_add(3, 3, 0) == 0);
    CHECK(building_count() == 1);
    for (int x = 2; x <= 4; x++) {
        check_tile(map_grid_offset(x, 3), TERRAIN_WATER, 0, 0);
    }
    check_tile(map_grid_offset(5, 3), TERRAIN_CLEAR, 0, 0);
}

static void reject_occupied_endpoint(void)
{
    prepare_river(2);
    int end = map_grid_offset(3, 3);
    building *wharf = building_create(BUILDING_WHARF, 3, 3);
    map_terrain_add(end, TERRAIN_BUILDING);
    map_building_set(end, wharf->id);
    grid_slice blocked = { 0 };
    int length, direction;
    CHECK(!map_bridge_calculate_length_direction(2, 3, &length, &direction, &blocked));
    CHECK(!map_bridge_add(2, 3, 0));
    CHECK(building_count() == 2);
    check_tile(map_grid_offset(2, 3), TERRAIN_WATER, 0, 0);
    check_tile(end, TERRAIN_WATER | TERRAIN_BUILDING, wharf->id, 0);
}

static void place_from_opposite_bank(void)
{
    prepare_river(5);
    int length, direction;
    CHECK(map_bridge_calculate_length_direction(2, 3, &length, &direction, 0) == map_grid_offset(6, 3));
    CHECK(map_bridge_add(6, 3, 1) == 5);
    unsigned int id = map_building_at(map_grid_offset(6, 3));
    CHECK(id && building_get(id)->type == BUILDING_SHIP_BRIDGE);
    map_bridge_repair_tiles();
    int span = TERRAIN_WATER | TERRAIN_ROAD | TERRAIN_BUILDING;
    check_tile(map_grid_offset(6, 3), span, id, 10);
    check_tile(map_grid_offset(2, 3), span, id, 8);
    check_tile(map_grid_offset(7, 3), TERRAIN_CLEAR, 0, 0);
}

static void repair_dry_road(void)
{
    prepare_river(3);
    CHECK(map_bridge_add(2, 3, 0) == 3);
    unsigned int id = map_building_at(map_grid_offset(2, 3));
    CHECK(id && building_get(id)->type == BUILDING_LOW_BRIDGE);

    // #1998: a dry road refers to a valid bridge elsewhere on the map.
    int road = map_grid_offset(6, 5);
    map_terrain_set(road, TERRAIN_ROAD | TERRAIN_BUILDING | TERRAIN_MEADOW);
    map_building_set(road, id);
    map_sprite_bridge_set(road, 4);
    building *block = building_create(BUILDING_ROADBLOCK, 6, 6);
    map_terrain_set(block->grid_offset, TERRAIN_ROAD | TERRAIN_BUILDING);
    map_building_set(block->grid_offset, block->id);
    map_sprite_animation_set(block->grid_offset, 2);

    for (int pass = 0; pass < 2; pass++) {
        map_bridge_repair_tiles();
        check_tile(road, TERRAIN_ROAD | TERRAIN_MEADOW, 0, 0);
        check_tile(block->grid_offset, TERRAIN_ROAD | TERRAIN_BUILDING, block->id, 2);
        int span = TERRAIN_WATER | TERRAIN_ROAD | TERRAIN_BUILDING;
        check_tile(map_grid_offset(2, 3), span, id, 2);
        check_tile(map_grid_offset(3, 3), span, id, 6);
        check_tile(map_grid_offset(4, 3), span, id, 4);
    }
}

static void repair_deleted_bridge(void)
{
    prepare_river(3);
    CHECK(map_bridge_add(2, 3, 0) == 3);
    int start = map_grid_offset(2, 3);
    unsigned int id = map_building_at(start);
    int road = map_grid_offset(6, 5);
    map_terrain_set(road, TERRAIN_ROAD | TERRAIN_BUILDING);
    map_building_set(road, id);
    // The first attempt to clear the road deleted the bridge and only its first tile.
    building_get(id)->state = BUILDING_STATE_UNUSED;
    map_terrain_set(start, TERRAIN_WATER);
    map_building_set(start, 0);
    map_sprite_clear_tile(start);
    map_terrain_add(start + 1, TERRAIN_SHALLOW_WATER);
    map_bridge_repair_tiles();
    check_tile(start, TERRAIN_WATER, 0, 0);
    check_tile(start + 1, TERRAIN_WATER | TERRAIN_SHALLOW_WATER, 0, 0);
    check_tile(start + 2, TERRAIN_WATER, 0, 0);
    check_tile(road, TERRAIN_ROAD, 0, 0);
}

int main(void)
{
    reject_stale_preview();
    reject_occupied_endpoint();
    place_from_opposite_bank();
    repair_dry_road();
    repair_deleted_bridge();
    return 0;
}
