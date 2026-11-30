#!/bin/sh
# Moves completed DAX AP files from the DAX drop folder to the Claim Statements inbound folder, so the Generator
# never reads a half-written file. Behaviour of the former DAXAPFileTransfer.ps1: only files that match the pattern
# and were modified since the start of yesterday (UTC) are moved; each file must stop growing first; the source is
# deleted after a verified copy.
#
#   DAX_AP_SOURCE          required, folder DAX writes to
#   DAX_AP_TARGET          required, the "DAX AP Inbound" folder of the Claim Statements application
#   DAX_AP_PATTERN         default DAXAP_BPS*_ClmStmt_*.csv (case-insensitive)
#   DAX_AP_STABLE_SECONDS  default 60, the wait between size checks
#
# Exit codes: 0 done (including "no files"), 1 at least one file failed, 2 bad configuration.

if [ -z "$DAX_AP_SOURCE" ] || [ -z "$DAX_AP_TARGET" ]; then
    echo "DAX_AP_SOURCE and DAX_AP_TARGET must be set." >&2
    exit 2
fi
if [ ! -d "$DAX_AP_SOURCE" ] || [ ! -d "$DAX_AP_TARGET" ]; then
    echo "The source and target folders must exist." >&2
    exit 2
fi

pattern="${DAX_AP_PATTERN:-DAXAP_BPS*_ClmStmt_*.csv}"
interval="${DAX_AP_STABLE_SECONDS:-60}"
now=$(date -u +%s)
oldest=$((now - now % 86400 - 86400))
failed=0
found=0

move_file() {
    file="$1"
    name=$(basename "$file")
    last=-1
    size=$(stat -c %s "$file") || return 1
    while [ "$size" != "$last" ]; do
        echo "File size changed, last: $last, new: $size. Waiting to verify the file is complete."
        last="$size"
        sleep "$interval"
        size=$(stat -c %s "$file") || return 1
    done

    # Copy under a temporary name and rename inside the target folder, which is atomic, so the importer never
    # sees a partial file.
    temporary="$DAX_AP_TARGET/$name.part"
    echo "Copying $name to $DAX_AP_TARGET"
    if ! cp "$file" "$temporary" || ! cmp -s "$file" "$temporary" || ! mv -f "$temporary" "$DAX_AP_TARGET/$name"; then
        rm -f "$temporary"
        return 1
    fi
    echo "Deleting $file"
    rm -f "$file"
}

list=$(find "$DAX_AP_SOURCE" -maxdepth 1 -type f -iname "$pattern") || exit 1

# One file per line; the DAX file names contain no spaces or line breaks.
for file in $list; do
    found=$((found + 1))
    modified=$(stat -c %Y "$file") || { failed=1; continue; }
    if [ "$modified" -lt "$oldest" ]; then
        echo "Not processing $file: modified before the start of yesterday."
        continue
    fi
    echo "Found $file"
    if ! move_file "$file"; then
        echo "Failed to move $file" >&2
        failed=1
    fi
done

if [ "$found" -eq 0 ]; then
    echo "No files found."
fi
exit "$failed"
