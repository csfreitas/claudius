#include "platform/prefs.h"

#include "core/log.h"
#include "core/file.h"
#include "platform/platform.h"

#include <stdlib.h>
#include <stdio.h>
#include <string.h>

typedef struct {
    const char *filename;
    int retrieved;
    char location[FILE_NAME_MAX];
} directory;

static struct {
    directory data;
    directory user;
    int location_printed;
} prefs = {
    { .filename = "data_dir.txt" },
    { .filename = "user_dir.txt" }
};

// A launcher profile belongs to this process, never to the shared Augustus preferences.
static char profile[FILE_NAME_MAX];

int pref_use_profile(const char *path)
{
    if (!path) {
        return 1;
    }
    if (!*path || strlen(path) + 64 >= sizeof(profile)) {
        return 0;
    }
#ifdef _WIN32
    if (!((path[0] >= 'A' && path[0] <= 'Z') || (path[0] >= 'a' && path[0] <= 'z')) ||
        path[1] != ':' || (path[2] != '/' && path[2] != '\\')) {
        return 0;
    }
#else
    if (*path != '/') {
        return 0;
    }
#endif
    snprintf(profile, sizeof(profile), "%s/", path);
    snprintf(prefs.user.location, FILE_NAME_MAX, "%s", path);
    prefs.user.retrieved = 1;
    return 1;
}

const char *pref_profile_path(void)
{
    return *profile ? profile : 0;
}

static FILE *open_pref_file(const char *filename, const char *mode)
{
    const char *pref_dir = platform_get_pref_path();
    if (!prefs.location_printed) {
        log_info("Pref dir location:", pref_dir ? pref_dir : ".", 0);
        prefs.location_printed = 1;
    }
    size_t file_len = strlen(filename) + strlen(pref_dir) + 1;
    char *pref_file = malloc(file_len * sizeof(char));
    if (!pref_file) {
        return 0;
    }
    snprintf(pref_file, file_len, "%s%s", pref_dir ? pref_dir : "", filename);
    FILE *fp = *profile ? file_open(pref_file, mode) : fopen(pref_file, mode);
    free(pref_file);
    return fp;
}

static const char *retrieve_directory(directory *dir)
{
    if (dir->retrieved) {
        return dir->location;
    }
    FILE *fp = open_pref_file(dir->filename, "r");
    if (fp) {
        size_t length = fread(dir->location, 1, FILE_NAME_MAX - 1, fp);
        fclose(fp);
        if (length > 0) {
            dir->location[length] = 0;
        }
        dir->retrieved = 1;
    }
    return dir->location;
}

static void save_directory(directory *dir, const char *location)
{
    snprintf(dir->location, FILE_NAME_MAX, "%s", location);
    FILE *fp = open_pref_file(dir->filename, "w");
    if (fp) {
        fwrite(location, 1, strlen(location), fp);
        fclose(fp);
    }
    dir->retrieved = 1;
}

const char *pref_data_dir(void)
{
    return retrieve_directory(&prefs.data);
}

void pref_save_data_dir(const char *data_dir)
{
    save_directory(&prefs.data, data_dir);
}

const char *pref_user_dir(void)
{
    return retrieve_directory(&prefs.user);
}

void pref_save_user_dir(const char *user_dir)
{
    if (!*profile) {
        save_directory(&prefs.user, user_dir);
    }
}
