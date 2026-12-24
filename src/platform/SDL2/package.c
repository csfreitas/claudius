#include "package.h"

#include "core/dir.h"
#include "core/file.h"
#include "game/system.h"
#include "platform/file_manager.h"
#include "platform/platform.h"

#include <windows.h>
#include <bcrypt.h>
#include <string.h>

static const struct {
    const char *path;
    const char *sha256;
    int required;
} assets[] = {
#include "claudius_assets.inc"
};

static int matches(FILE *file, BCRYPT_ALG_HANDLE sha, const char *expected)
{
    BCRYPT_HASH_HANDLE hash;
    if (BCryptCreateHash(sha, &hash, NULL, 0, NULL, 0, 0) < 0) {
        return 0;
    }
    unsigned char buffer[16384], digest[32];
    size_t n;
    int ok = 1;
    while ((n = fread(buffer, 1, sizeof(buffer), file)) > 0) {
        if (BCryptHashData(hash, buffer, (ULONG) n, 0) < 0) {
            ok = 0;
            break;
        }
    }
    ok = ok && !ferror(file) && BCryptFinishHash(hash, digest, sizeof(digest), 0) >= 0;
    BCryptDestroyHash(hash);
    const char *hex = "0123456789abcdef";
    for (size_t i = 0; ok && i < sizeof(digest); i++) {
        ok = expected[2 * i] == hex[digest[i] >> 4] && expected[2 * i + 1] == hex[digest[i] & 15];
    }
    return ok;
}

static void problem(int report, const char *reason, const char *path)
{
    if (report) {
        printf("%s\t%s\n", reason, path);
    } else {
        char message[512];
        snprintf(message, sizeof(message),
            "The graphics do not match this build of Claudius (%s).\n\n%s\n\n"
            "Extract the entire ZIP into a new folder and run Claudius.exe.", system_version(), path);
        system_show_error_message_box("Claudius", message);
    }
}

int package_check_assets(int report)
{
    const char *base = platform_get_base_path();
    char root[FILE_NAME_MAX];
    // Only the directory next to this executable may supply the packaged artwork.
    if (!base || snprintf(root, sizeof(root), "%s/" ASSETS_DIR_NAME, base) >= FILE_NAME_MAX ||
        strcmp(root, platform_file_manager_get_directory_for_location(PATH_LOCATION_ASSET, "")) != 0) {
        problem(report, "missing", ASSETS_DIR_NAME);
        return 0;
    }
    BCRYPT_ALG_HANDLE sha;
    if (BCryptOpenAlgorithmProvider(&sha, BCRYPT_SHA256_ALGORITHM, NULL, 0) < 0) {
        problem(report, "unreadable", ASSETS_DIR_NAME);
        return 0;
    }
    int ok = 1;
    for (size_t i = 0; i < sizeof(assets) / sizeof(assets[0]); i++) {
        if (!assets[i].required && !report) {
            continue;
        }
        char path[FILE_NAME_MAX];
        int length = snprintf(path, sizeof(path), "%s/%s", root, assets[i].path);
        FILE *file = length >= 0 && length < FILE_NAME_MAX ? file_open(path, "rb") : NULL;
        int valid = file && matches(file, sha, assets[i].sha256);
        const char *reason = file ? "changed" : "missing";
        if (file) {
            file_close(file);
        }
        if (!valid) {
            problem(report, assets[i].required ? reason : "optional", assets[i].path);
            if (assets[i].required) {
                ok = 0;
                if (!report) {
                    break;
                }
            }
        }
    }
    BCryptCloseAlgorithmProvider(sha, 0);
    // The image loader consumes every XML in this directory, even leftovers from older releases.
    if (ok) {
        const dir_listing *files = dir_find_files_with_extension(ASSETS_DIRECTORY "/Graphics", "xml");
        if (files->num_files != CLAUDIUS_GRAPHICS_XML_COUNT) {
            for (int i = 0; i < files->num_files; i++) {
                char path[FILE_NAME_MAX];
                snprintf(path, sizeof(path), "Graphics/%s", files->files[i].name);
                size_t j = 0;
                while (j < sizeof(assets) / sizeof(assets[0]) &&
                    platform_file_manager_compare_filename(path, assets[j].path) != 0) {
                    j++;
                }
                if (j == sizeof(assets) / sizeof(assets[0])) {
                    problem(report, "unexpected", path);
                    return 0;
                }
            }
            problem(report, "unreadable", "Graphics");
            return 0;
        }
    }
    if (report && ok) {
        printf("OK\t%s\n", system_version());
    }
    return ok;
}
