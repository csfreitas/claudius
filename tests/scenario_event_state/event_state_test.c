#include "core/log.h"
#include "empire/city.h"
#include "map/grid.h"
#include "scenario/custom_variable.h"
#include "scenario/event/parameter_data.h"
#include "widget/map_editor.h"
#include "game/save_version.h"
#include "scenario/event/action_handler.h"
#include "scenario/event/condition_handler.h"
#include "scenario/event/controller.h"
#include "scenario/event/event.h"
#include "scenario/event/formula.h"

#include <stdio.h>
#include <stdlib.h>
#include <string.h>

#define CHECK(test) do { if (!(test)) { fprintf(stderr, "Failed at line %d: %s\n", __LINE__, #test); exit(1); } } while (0)

static int errors;
void log_error(const char *message, const char *param, int number) { errors++; }
void log_info(const char *message, const char *param, int number) {}
int scenario_event_formula_check(scenario_formula_t *formula) { return 1; }

// The fixture has no actions, conditions or events.
void scenario_event_new(scenario_event_t *e, unsigned int pos) { abort(); }
int scenario_event_is_active(const scenario_event_t *e) { abort(); }
void scenario_event_save_state(buffer *b, scenario_event_t *e) { abort(); }
void scenario_event_load_state(buffer *b, scenario_event_t *e, int v) { abort(); }
void scenario_event_link_condition_group(scenario_event_t *e, scenario_condition_group_t *g) { abort(); }
void scenario_event_link_action(scenario_event_t *e, scenario_action_t *a) { abort(); }
void scenario_condition_group_save_state(buffer *b, const scenario_condition_group_t *g, int type, int32_t id) { abort(); }
void scenario_condition_group_load_state(buffer *b, scenario_condition_group_t *g, int *type, int32_t *id) { abort(); }
void scenario_condition_load_state(buffer *b, scenario_condition_group_t *g, scenario_condition_t *c) { abort(); }
void scenario_action_type_save_state(buffer *b, const scenario_action_t *a, int type, int32_t id) { abort(); }
unsigned int scenario_action_type_load_state(buffer *b, scenario_action_t *a, int *type, int32_t *id, int v) { abort(); }
unsigned int scenario_action_type_load_allowed_building(scenario_action_t *a, int id, unsigned int i) { abort(); }

// Unrelated game services must stay out of a save/load round trip.
empire_city *empire_city_get(int id) { abort(); }
int empire_city_get_for_trade_route(int id) { abort(); }
grid_slice *map_grid_get_grid_slice_from_corner_offsets(int a, int b) { abort(); }
int map_grid_get_corner_offsets_from_grid_slice(const grid_slice *s, int *a, int *b) { abort(); }
grid_slice *map_grid_get_grid_slice_from_center(int x, int r) { abort(); }
unsigned int scenario_custom_variable_get_id_by_name(const uint8_t *s) { abort(); }
unsigned int scenario_custom_variable_count(void) { abort(); }
int scenario_custom_variable_exists(unsigned int id) { abort(); }
const uint8_t *scenario_custom_variable_get_text_display(unsigned int id) { abort(); }
void scenario_custom_variable_set_text_display(unsigned int id, const uint8_t *s) { abort(); }
int scenario_custom_variable_get_value(unsigned int id) { abort(); }
void scenario_event_init(scenario_event_t *e) { abort(); }
int scenario_event_decrease_pause_time(scenario_event_t *e, int days) { abort(); }
int scenario_event_conditional_execute(scenario_event_t *e) { abort(); }
int scenario_event_uses_custom_variable(const scenario_event_t *e, int id) { abort(); }
int scenario_event_formula_evaluate(scenario_formula_t *f) { abort(); }
parameter_type scenario_events_parameter_data_get_action_parameter_type(action_types a, int i, int *min, int *max) { abort(); }
parameter_type scenario_events_parameter_data_get_condition_parameter_type(condition_types c, int i, int *min, int *max) { abort(); }
void scenario_parameters_foreach_in_action(scenario_action_t *a, void (*fn)(scenario_action_t *, int **, int)) { abort(); }
void scenario_parameters_foreach_in_condition(scenario_condition_t *c, void (*fn)(scenario_condition_t *, int **, int)) { abort(); }
void widget_map_editor_clear_draw_context_event_tiles(void) { abort(); }
int widget_map_editor_add_draw_context_event_tile(int x, int id) { abort(); }

static void append(unsigned int id)
{
    CHECK(scenario_formula_add((const uint8_t *) "42", 0, 100) == id);
    CHECK(scenario_text_get_new((const uint8_t *) "Carthago") == id);
    uint32_t ids[DECISION_MAX] = { id, id, 0, 0 };
    CHECK(scenario_decision_get_new(ids, 37) == id);
}

static void roundtrip(unsigned int count, int legacy)
{
    buffer b[6] = { 0 };
    scenario_events_clear();
    for (unsigned int i = 1; i <= count; i++) {
        append(i);
    }
    scenario_events_save_state(b, b + 1, b + 2, b + 3, b + 4, b + 5);
    for (int i = 3; i < 6; i++) {
        CHECK(!b[i].overflow && b[i].index == b[i].size);
        CHECK(buffer_load_dynamic_array(&b[i]) == count);
        if (legacy) {
            // Older writers counted reserved ID 0 and left one unwritten slot at the end.
            buffer_set(&b[i], 12);
            size_t width = buffer_read_u32(&b[i]);
            b[i].data = realloc(b[i].data, b[i].size + width);
            CHECK(b[i].data);
            memset(b[i].data + b[i].size, 0xa5, width);
            b[i].size += width;
            buffer_reset(&b[i]);
            buffer_write_u32(&b[i], (uint32_t) b[i].size);
            buffer_set(&b[i], 8);
            buffer_write_u32(&b[i], count + 1);
        }
    }
    scenario_events_load_state(b, b + 1, b + 2, b + 3, b + 4, b + 5, SCENARIO_CURRENT_VERSION);
    CHECK(!errors);
    for (unsigned int i = 1; i <= count; i++) {
        CHECK(!strcmp((const char *) scenario_formula_get(i)->formatted_calculation, "42"));
        CHECK(!strcmp((const char *) scenario_text_get_text(i), "Carthago"));
        CHECK(scenario_decision_get(i)->text_ids[0] == i && scenario_decision_get(i)->time_left == 37);
    }
    append(count + 1);
    for (int i = 0; i < 6; i++) {
        CHECK(!b[i].overflow);
        free(b[i].data);
    }
}

static void reject_bad_first_id(void)
{
    buffer b[6] = { 0 };
    scenario_events_clear();
    append(1);
    append(2);
    scenario_events_save_state(b, b + 1, b + 2, b + 3, b + 4, b + 5);
    for (int i = 3; i < 6; i++) {
        buffer_load_dynamic_array(&b[i]);
        buffer_write_u32(&b[i], 99);
    }
    scenario_events_load_state(b, b + 1, b + 2, b + 3, b + 4, b + 5, SCENARIO_CURRENT_VERSION);
    CHECK(errors == 3);
    append(1);
    for (int i = 0; i < 6; i++) {
        free(b[i].data);
    }
}

int main(void)
{
    for (int legacy = 0; legacy <= 1; legacy++) {
        roundtrip(0, legacy);
        roundtrip(1, legacy);
        roundtrip(128, legacy);
    }
    reject_bad_first_id();
    puts("7 scenario event save/load cases, 0 failures");
    return 0;
}
