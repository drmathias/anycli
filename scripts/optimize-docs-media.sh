#!/usr/bin/env bash
# SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
#
# SPDX-License-Identifier: MIT

# Converts source docs media to web-friendly formats in place.
# - GIF recordings become WebM + MP4 with a WebP poster.
# - PNG screenshots become lossless WebP.
# Requires ffmpeg and cwebp.

set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
images_dir="$repo_root/docs/images"

for command in ffmpeg cwebp; do
    if ! command -v "$command" >/dev/null 2>&1; then
        printf 'Missing required command: %s\n' "$command" >&2
        exit 1
    fi
done

while IFS= read -r -d '' gif_path; do
    base_path="${gif_path%.gif}"
    webm_path="$base_path.webm"
    mp4_path="$base_path.mp4"
    poster_path="$base_path.webp"

    ffmpeg -nostdin -y -loglevel error -i "$gif_path" -an \
        -vf "scale=trunc(iw/2)*2:trunc(ih/2)*2" \
        -c:v libvpx-vp9 -pix_fmt yuv420p -b:v 0 -crf 32 \
        "$webm_path"
    ffmpeg -nostdin -y -loglevel error -i "$gif_path" -an \
        -vf "scale=trunc(iw/2)*2:trunc(ih/2)*2" \
        -c:v libx264 -preset slow -crf 23 -pix_fmt yuv420p -movflags +faststart \
        "$mp4_path"
    ffmpeg -nostdin -y -loglevel error -i "$gif_path" -frames:v 1 \
        -c:v libwebp -quality 85 \
        "$poster_path"

    rm "$gif_path"
    printf 'Converted %s -> .webm, .mp4, .webp\n' "${gif_path#$repo_root/}"
done < <(find "$images_dir" -type f -name '*.gif' -print0 | sort -z)

while IFS= read -r -d '' png_path; do
    webp_path="${png_path%.png}.webp"
    cwebp -quiet -lossless -z 9 "$png_path" -o "$webp_path"
    rm "$png_path"
    printf 'Converted %s -> .webp\n' "${png_path#$repo_root/}"
done < <(find "$images_dir" -type f -name '*.png' -print0 | sort -z)
