#include "template.h"

#include "core/encoding.h"
#include "core/file.h"
#include "core/lang.h"
#include "core/locale.h"
#include "empire/object.h"
#include "game/campaign.h"
#include "game/campaign/mission.h"
#include "game/file_io.h"
#include "scenario/custom_messages.h"

#include <limits.h>
#include <stdlib.h>
#include <string.h>

static void escaped(FILE *out, const char *s)
{
    for (; *s; s++) {
        switch (*s) {
            case '<': fputs("&lt;", out); break;
            case '>': fputs("&gt;", out); break;
            case '&': fputs("&amp;", out); break;
            case '"': fputs("&quot;", out); break;
            default: if ((unsigned char) *s >= 32 || strchr("\n\r\t", *s)) {
                fputc(*s, out);
            }
        }
    }
}

static int field(FILE *out, const char *kind, const char *stem, const uint8_t *uid,
    const char *key, const uint8_t *value)
{
    if (!value || !*value) {
        return 1;
    }
    size_t length = strlen((const char *) value);
    if (length > (INT_MAX - 8) / 4) {
        return 0;
    }
    int capacity = (int) length * 4 + 8;
    char *utf8 = malloc(capacity);
    if (!utf8) {
        return 0;
    }
    char id[FILE_NAME_MAX * 4] = { 0 };
    if (uid) {
        encoding_to_utf8(uid, id, sizeof(id), 0);
    }
    encoding_to_utf8(value, utf8, capacity, 0);
    fprintf(out, "<row kind=\"%s\" key=\"%s\" scenario=\"", kind, key);
    escaped(out, stem);
    fputs("\" id=\"", out);
    escaped(out, id);
    fputs("\"><source>", out);
    escaped(out, utf8);
    fputs("</source><translation/></row>\n", out);
    free(utf8);
    return !ferror(out);
}

static int export_scenario(FILE *out, const campaign_scenario *item)
{
    const char *path = item->path;
    if (!path || strstr(path, "../") || strpbrk(path, "\\:") || strlen(path) >= FILE_NAME_MAX) {
        return 0;
    }
    char stem[FILE_NAME_MAX];
    snprintf(stem, sizeof(stem), "%s", file_remove_path(path));
    file_remove_extension(stem);
    const campaign_mission *mission = campaign_mission_current(item->id);
    if (!mission || (mission->first_scenario == (int) item->id &&
        !field(out, "mission", stem, 0, "title", mission->title)) ||
        !field(out, "scenario", stem, 0, "name", item->name) ||
        !field(out, "scenario", stem, 0, "description", item->description)) {
        return 0;
    }

    size_t size;
    uint8_t *bytes = game_campaign_load_file(path, &size);
    if (!bytes || !size || size > INT_MAX) {
        free(bytes);
        return 0;
    }
    buffer buf;
    buffer_init(&buf, bytes, (int) size);
    int save = file_has_extension(path, "sav") || file_has_extension(path, "svx");
    int ok = game_file_io_load_translation_source(&buf, save);
    free(bytes);
    if (!ok) {
        return 0;
    }
    for (int i = 1; i <= custom_messages_count(); i++) {
        custom_message_t *m = custom_messages_get(i);
        if (!m->in_use || !m->linked_uid || !m->linked_uid->text || !*m->linked_uid->text) {
            continue;
        }
        const uint8_t *uid = m->linked_uid->text;
        if (!field(out, "message", stem, uid, "title", custom_messages_get_source_title(m)) ||
            !field(out, "message", stem, uid, "subtitle", custom_messages_get_source_subtitle(m)) ||
            !field(out, "message", stem, uid, "text", custom_messages_get_source_text(m))) {
            return 0;
        }
    }
    for (int i = 0; i < empire_object_count(); i++) {
        full_empire_object *city = empire_object_get_full(i);
        if (city->in_use && city->obj.type == EMPIRE_OBJECT_CITY && city->city_custom_name[0]) {
            char id[16];
            snprintf(id, sizeof(id), "%d", i);
            city->city_custom_name[sizeof(city->city_custom_name) - 1] = 0;
            if (!field(out, "city", stem, (const uint8_t *) id, "name", city->city_custom_name)) {
                return 0;
            }
        }
    }
    return 1;
}

int campaign_export_template(const char *campaign, const char *output)
{
    if (!campaign || !*campaign || strpbrk(campaign, "/\\:") || !strcmp(campaign, ".") ||
        !strcmp(campaign, "..") || !strcmp(campaign, CAMPAIGN_ORIGINAL_NAME) || !lang_load(0)) {
        return 0;
    }
    encoding_determine(locale_determine_language());
    if (!game_campaign_load(campaign)) {
        return 0;
    }
    FILE *out = file_open(output, "wbx");
    if (!out) {
        return 0;
    }
    const campaign_info *info = game_campaign_get_info();
    fputs("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<project version=\"1\" campaign=\"", out);
    escaped(out, campaign);
    fputs("\">\n", out);
    int ok = field(out, "campaign", "", 0, "name", info->name) &&
        field(out, "campaign", "", 0, "description", info->description);
    int count = 0;
    const campaign_scenario *item;
    while (ok && (item = game_campaign_get_scenario(count)) != 0) {
        ok = export_scenario(out, item);
        count++;
    }
    if (ok && count) {
        fputs("</project>\n", out);
    }
    int success = ok && count && !ferror(out);
    return file_close(out) && success;
}
