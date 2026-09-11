#!/usr/bin/env python3
"""Export the game's creature portraits and summon icon references.

This is a read-only inspector for the installed game's Addressables data. It scans
NpcAttachment records for their npcIcon and renderIcon references, scans the
JournalTemplate for every Bestiary portrait, resolves those sprite references
through catalog.json, and writes its work products only beneath --output-root.
"""

from __future__ import annotations

import argparse
import base64
import csv
import json
import math
import re
import struct
import textwrap
from collections import Counter, defaultdict
from dataclasses import dataclass
from pathlib import Path
from typing import Any

import UnityPy
from PIL import Image, ImageDraw, ImageFont


UNITY_VERSION = "6000.0.64f1"
ADDRESSABLES_RELATIVE = Path("Fall of Avalon_Data/StreamingAssets/aa")
LOCATIONS_BUNDLE_NAME = "templates.locations_assets_all.bundle"
JOURNAL_TEMPLATE_KEY = "Templates/JournalTemplate--351b23220da10c64c9428da82d491c5d"
GUID_PATTERN = re.compile(r"^[0-9a-f]{32}$", re.IGNORECASE)
LOCATION_TEMPLATE_KEY_PATTERN = re.compile(
    r"^Templates\.Locations/(.+)--([0-9a-f]{32})$", re.IGNORECASE
)
RUNTIME_PATH_PREFIX = "{UnityEngine.AddressableAssets.Addressables.RuntimePath}"


@dataclass(frozen=True)
class CatalogLocation:
    internal_id: str
    dependency_key: str
    provider_id: str
    resource_type: str


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--game-root", required=True, type=Path)
    parser.add_argument("--output-root", required=True, type=Path)
    return parser.parse_args()


def int32(data: bytes, offset: int) -> int:
    return struct.unpack_from("<i", data, offset)[0]


def catalog_object(data: bytes, offset: int) -> Any:
    object_type = data[offset]
    offset += 1
    if object_type in (0, 1):
        byte_count = int32(data, offset)
        offset += 4
        encoding = "ascii" if object_type == 0 else "utf-16-le"
        return data[offset : offset + byte_count].decode(encoding)
    if object_type == 2:
        return struct.unpack_from("<H", data, offset)[0]
    if object_type == 3:
        return struct.unpack_from("<I", data, offset)[0]
    if object_type == 4:
        return int32(data, offset)
    if object_type == 5:
        byte_count = data[offset]
        return data[offset + 1 : offset + 1 + byte_count].decode("ascii")
    return None


def read_catalog(catalog_path: Path) -> tuple[dict[str, list[CatalogLocation]], list[str], str]:
    """Decode Addressables' compact catalog into keyed resource locations."""
    catalog = json.loads(catalog_path.read_text(encoding="utf-8"))
    bucket_data = base64.b64decode(catalog["m_BucketDataString"])
    key_data = base64.b64decode(catalog["m_KeyDataString"])
    entry_data = base64.b64decode(catalog["m_EntryDataString"])
    internal_ids = catalog["m_InternalIds"]
    provider_ids = catalog["m_ProviderIds"]
    resource_types = catalog["m_resourceTypes"]

    bucket_count = int32(bucket_data, 0)
    offset = 4
    bucket_entries: list[tuple[Any, list[int]]] = []
    for _ in range(bucket_count):
        key_offset = int32(bucket_data, offset)
        entry_count = int32(bucket_data, offset + 4)
        offset += 8
        entry_indexes = [int32(bucket_data, offset + item * 4) for item in range(entry_count)]
        offset += entry_count * 4
        bucket_entries.append((catalog_object(key_data, key_offset), entry_indexes))

    location_count = int32(entry_data, 0)
    key_locations: dict[str, list[CatalogLocation]] = defaultdict(list)
    for key, entry_indexes in bucket_entries:
        if not isinstance(key, str):
            continue
        for entry_index in entry_indexes:
            if entry_index < 0 or entry_index >= location_count:
                continue
            entry_offset = 4 + entry_index * 28
            (
                internal_id_index,
                provider_index,
                dependency_key_index,
                _dependency_hash,
                _data_index,
                _primary_key_index,
                resource_type_index,
            ) = struct.unpack_from("<7i", entry_data, entry_offset)

            def indexed(values: list[Any], index: int) -> Any:
                return values[index] if 0 <= index < len(values) else ""

            # ContentCatalogData.CreateLocator treats DependencyKeyIndex as an
            # index into its decoded bucket/key table. It is not an InternalIds
            # index, even though the two happen to have overlapping integer
            # ranges in this catalog.
            dependency_key = ""
            if 0 <= dependency_key_index < len(bucket_entries):
                candidate_key = bucket_entries[dependency_key_index][0]
                dependency_key = candidate_key if isinstance(candidate_key, str) else ""

            resource_type = indexed(resource_types, resource_type_index)
            if isinstance(resource_type, dict):
                resource_type = resource_type.get("m_ClassName", "")

            key_locations[key].append(
                CatalogLocation(
                    internal_id=indexed(internal_ids, internal_id_index),
                    dependency_key=dependency_key,
                    provider_id=indexed(provider_ids, provider_index),
                    resource_type=resource_type if isinstance(resource_type, str) else "",
                )
            )
    return dict(key_locations), internal_ids, catalog.get("m_BuildResultHash", "")


def reference_guid(value: Any) -> str:
    """Return an ARSpriteReference address (or regular serialized GUID) safely."""
    if not isinstance(value, dict):
        return ""
    sprite_reference = value.get("arSpriteReference", value)
    if not isinstance(sprite_reference, dict):
        return ""
    address = sprite_reference.get("address", sprite_reference.get("_guid", ""))
    return address.lower() if isinstance(address, str) and GUID_PATTERN.fullmatch(address) else ""


def npc_template_guid(value: Any) -> str:
    if not isinstance(value, dict):
        return ""
    guid = value.get("_guid", "")
    return guid.lower() if isinstance(guid, str) and GUID_PATTERN.fullmatch(guid) else ""


def component_trees(game_object: Any) -> list[tuple[int, dict[str, Any]]]:
    trees: list[tuple[int, dict[str, Any]]] = []
    for component_index, component_reference in enumerate(game_object.m_Component):
        pointer = getattr(component_reference, "component", component_reference)
        object_reader = pointer.assetsfile.objects.get(pointer.path_id)
        if object_reader is None or object_reader.type.name != "MonoBehaviour":
            continue
        try:
            tree = object_reader.read_typetree()
        except Exception:
            continue
        if isinstance(tree, dict):
            trees.append((component_index, tree))
    return trees


def is_npc_attachment(tree: dict[str, Any]) -> bool:
    return all(field in tree for field in ("npcTemplate", "npcIcon", "renderIcon", "visualPrefab"))


def location_template_index(key_locations: dict[str, list[CatalogLocation]]) -> dict[str, list[tuple[str, str]]]:
    """Map prefab stem to Addressables LocationTemplate key and GUID suffix."""
    output: dict[str, list[tuple[str, str]]] = defaultdict(list)
    for key in key_locations:
        match = LOCATION_TEMPLATE_KEY_PATTERN.fullmatch(key)
        if not match:
            continue
        stem = match.group(1).rsplit("/", 1)[-1].lower()
        output[stem].append((key, match.group(2).lower()))
    return output


def find_location_template(
    prefab_name: str, template_index: dict[str, list[tuple[str, str]]]
) -> tuple[str, str, str, list[str]]:
    candidates = template_index.get(prefab_name.lower(), [])
    candidate_keys = [key for key, _ in candidates]
    unique_guids = sorted({guid for _, guid in candidates})
    if len(unique_guids) == 1:
        key = next(key for key, guid in candidates if guid == unique_guids[0])
        return unique_guids[0], key, "matched", candidate_keys
    if not candidates:
        return "", "", "not-found", []
    return "", "", "ambiguous", candidate_keys


def inventory_npc_attachments(
    locations_bundle: Path, template_index: dict[str, list[tuple[str, str]]]
) -> tuple[list[dict[str, Any]], list[dict[str, str]]]:
    environment = UnityPy.load(str(locations_bundle))
    items: list[dict[str, Any]] = []
    failures: list[dict[str, str]] = []
    for prefab_path, object_reader in environment.container.items():
        if object_reader.type.name != "GameObject" or not prefab_path.lower().endswith(".prefab"):
            continue
        try:
            game_object = object_reader.read()
            for component_index, tree in component_trees(game_object):
                if not is_npc_attachment(tree):
                    continue
                location_guid, location_key, match_status, candidate_keys = find_location_template(
                    game_object.m_Name, template_index
                )
                native_icon_guid = reference_guid(tree.get("npcIcon"))
                render_icon_guid = reference_guid(tree.get("renderIcon"))
                if native_icon_guid:
                    artwork_status = "native-icon"
                elif render_icon_guid:
                    artwork_status = "unresolved-render"
                else:
                    artwork_status = "no-artwork"
                items.append(
                    {
                        "prefab_path": prefab_path,
                        "prefab_name": game_object.m_Name,
                        "component_index": component_index,
                        "location_template_guid": location_guid,
                        "location_template_key": location_key,
                        "location_template_match": match_status,
                        "location_template_candidates": candidate_keys,
                        "npc_template_guid": npc_template_guid(tree.get("npcTemplate")),
                        "native_icon_guid": native_icon_guid,
                        "native_icon_status": "pending" if native_icon_guid else "not-applicable",
                        "native_icon_bundle": "",
                        "native_icon_png": "",
                        "native_icon_error": "",
                        "render_icon_guid": render_icon_guid,
                        "artwork_status": artwork_status,
                        "render_status": "not-applicable" if not render_icon_guid else "pending",
                        "render_bundle": "",
                        "source_png": "",
                        "draft_png": "",
                        "error": "",
                    }
                )
        except Exception as exc:
            failures.append({"prefab_path": prefab_path, "error": repr(exc)})
    return sorted(items, key=lambda item: (item["prefab_path"].lower(), item["component_index"])), failures


def pointer_path_id(value: Any) -> int:
    if isinstance(value, dict):
        path_id = value.get("m_PathID", 0)
        return path_id if isinstance(path_id, int) else 0
    return 0


def inventory_bestiary_entries(journal_bundle: Path) -> tuple[list[dict[str, Any]], list[dict[str, str]]]:
    """Read every BeastiaryData managed reference from JournalTemplate."""
    environment = UnityPy.load(str(journal_bundle))
    objects = {object_reader.path_id: object_reader for object_reader in environment.objects}
    game_object_names: dict[int, str] = {}
    transform_to_game_object: dict[int, int] = {}
    game_object_to_transform: dict[int, int] = {}
    transform_parents: dict[int, int] = {}

    for object_reader in environment.objects:
        if object_reader.type.name != "GameObject":
            continue
        try:
            tree = object_reader.read_typetree()
            game_object_names[object_reader.path_id] = tree.get("m_Name", "")
            for component in tree.get("m_Component", []):
                component_id = pointer_path_id(component.get("component", {}))
                component_reader = objects.get(component_id)
                if component_reader is not None and component_reader.type.name == "Transform":
                    transform_to_game_object[component_id] = object_reader.path_id
                    game_object_to_transform[object_reader.path_id] = component_id
                    break
        except Exception:
            continue

    for transform_id in transform_to_game_object:
        try:
            tree = objects[transform_id].read_typetree()
            transform_parents[transform_id] = pointer_path_id(tree.get("m_Father", {}))
        except Exception:
            transform_parents[transform_id] = 0

    def hierarchy_path(game_object_id: int) -> str:
        names: list[str] = []
        transform_id = game_object_to_transform.get(game_object_id, 0)
        visited: set[int] = set()
        while transform_id and transform_id not in visited:
            visited.add(transform_id)
            current_game_object_id = transform_to_game_object.get(transform_id, 0)
            name = game_object_names.get(current_game_object_id, "")
            if name:
                names.append(name)
            transform_id = transform_parents.get(transform_id, 0)
        return "/".join(reversed(names))

    entries: list[dict[str, Any]] = []
    failures: list[dict[str, str]] = []
    for object_reader in environment.objects:
        if object_reader.type.name != "MonoBehaviour":
            continue
        try:
            tree = object_reader.read_typetree()
        except Exception as exc:
            failures.append({"path_id": str(object_reader.path_id), "error": repr(exc)})
            continue
        references = tree.get("references", {})
        reference_ids = references.get("RefIds", []) if isinstance(references, dict) else []
        references_by_id = {
            reference.get("rid"): reference
            for reference in reference_ids
            if isinstance(reference, dict) and isinstance(reference.get("rid"), int)
        }
        for reference in reference_ids:
            reference_type = reference.get("type", {}) if isinstance(reference, dict) else {}
            if reference_type.get("class") != "BeastiaryRuntime/BeastiaryData":
                continue
            data = reference.get("data", {})
            game_object_id = pointer_path_id(tree.get("m_GameObject", {}))
            object_name = game_object_names.get(game_object_id, f"entry-{object_reader.path_id}")
            entry_name = data.get("entryName", {}) if isinstance(data, dict) else {}
            image_guid = reference_guid(data.get("image")) if isinstance(data, dict) else ""
            condition_pointer = data.get("conditionForEntry", {}) if isinstance(data, dict) else {}
            condition_reference = references_by_id.get(condition_pointer.get("rid"), {})
            condition_data = condition_reference.get("data", {}) if isinstance(condition_reference, dict) else {}
            target_template_guids = sorted(
                {
                    npc_template_guid(target)
                    for target in condition_data.get("targetsOrAbstracts", [])
                    if npc_template_guid(target)
                }
            ) if isinstance(condition_data, dict) else []
            entries.append(
                {
                    "game_object_name": object_name,
                    "hierarchy_path": hierarchy_path(game_object_id),
                    "entry_name_override": entry_name.get("IdOverride", "") if isinstance(entry_name, dict) else "",
                    "entry_name_id": entry_name.get("ID", "") if isinstance(entry_name, dict) else "",
                    "target_template_guids": target_template_guids,
                    "matching_npc_attachments": [],
                    "image_guid": image_guid,
                    "image_status": "pending" if image_guid else "no-image",
                    "image_bundle": "",
                    "image_png": "",
                    "width": "",
                    "height": "",
                    "error": "",
                }
            )
    return sorted(entries, key=lambda item: item["hierarchy_path"].lower()), failures


def bundle_path_from_internal_id(addressable_root: Path, internal_id: str) -> Path | None:
    if not internal_id:
        return None
    relative = internal_id.replace(RUNTIME_PATH_PREFIX, "").lstrip("\\/").replace("\\", "/")
    if not relative.lower().startswith("standalonewindows64/"):
        return None
    path = addressable_root / relative
    return path if path.is_file() else None


def sprite_location(locations: list[CatalogLocation]) -> CatalogLocation | None:
    for location in locations:
        if location.resource_type.rsplit(".", 1)[-1] == "Sprite":
            return location
    return locations[0] if locations else None


def resolve_bundle_for_location(
    location: CatalogLocation | None,
    key_locations: dict[str, list[CatalogLocation]],
    addressable_root: Path,
) -> Path | None:
    dependency_locations = key_locations.get(location.dependency_key, []) if location else []
    bundle_location = next(
        (
            candidate for candidate in dependency_locations
            if candidate.resource_type.rsplit(".", 1)[-1] == "IAssetBundleResource"
        ),
        None,
    )
    return bundle_path_from_internal_id(
        addressable_root, bundle_location.internal_id if bundle_location else ""
    )


def bundle_for_catalog_key(
    key: str,
    key_locations: dict[str, list[CatalogLocation]],
    addressable_root: Path,
) -> Path | None:
    for location in key_locations.get(key, []):
        bundle_path = resolve_bundle_for_location(location, key_locations, addressable_root)
        if bundle_path is not None:
            return bundle_path
    return None


def load_sprite(
    sprite_guid: str,
    bundle_path: Path,
    sprite_cache: dict[tuple[str, str], Image.Image],
) -> Image.Image:
    cache_key = (str(bundle_path).lower(), sprite_guid.lower())
    cached = sprite_cache.get(cache_key)
    if cached is not None:
        return cached.copy()
    environment = UnityPy.load(str(bundle_path))
    for address, object_reader in environment.container.items():
        if address.lower() != sprite_guid.lower() or object_reader.type.name != "Sprite":
            continue
        image = object_reader.read().image.convert("RGBA")
        sprite_cache[cache_key] = image.copy()
        return image
    raise LookupError(f"Sprite {sprite_guid} was not present in {bundle_path.name}")


def safe_filename(value: str) -> str:
    value = re.sub(r"[^A-Za-z0-9._-]+", "-", value).strip(".-")
    return value or "unnamed"


def make_draft_crop(source: Image.Image) -> Image.Image:
    """Produce a square editing draft with tall, narrow silhouettes head-biased.

    Full transparent originals remain in ``sources``. Drafts retain all horizontal
    alpha bounds with roughly 12% padding. For a sufficiently tall and narrow
    source, the square instead frames its upper 55--65% (plus vertical padding),
    intentionally omitting lower-body detail; wide or nearly square sources retain
    their near-full silhouette with the former gentle upper bias.
    """
    rgba = source.convert("RGBA")
    alpha_bounds = rgba.getchannel("A").getbbox()
    if alpha_bounds is None:
        return Image.new("RGBA", (512, 512), (0, 0, 0, 0))
    left, top, right, bottom = alpha_bounds
    visible_width = right - left
    visible_height = bottom - top
    aspect_ratio = visible_height / max(visible_width, 1)
    if aspect_ratio >= 1.55:
        # A 60% top segment with 5% headroom and 5% lower padding is a 70% high
        # square. Its width also must preserve the complete visible width with
        # about 12% transparent padding on both sides.
        side = max(1, math.ceil(max(visible_width / 0.76, visible_height * 0.70)))
        center_y = top + visible_height * 0.30
    else:
        side = max(1, math.ceil(max(visible_width, visible_height) / 0.82))
        center_y = top + visible_height * 0.42
    center_x = (left + right) / 2
    crop_left = math.floor(center_x - side / 2)
    crop_top = math.floor(center_y - side / 2)

    crop = Image.new("RGBA", (side, side), (0, 0, 0, 0))
    intersection_left = max(0, crop_left)
    intersection_top = max(0, crop_top)
    intersection_right = min(rgba.width, crop_left + side)
    intersection_bottom = min(rgba.height, crop_top + side)
    if intersection_right > intersection_left and intersection_bottom > intersection_top:
        visible = rgba.crop((intersection_left, intersection_top, intersection_right, intersection_bottom))
        crop.alpha_composite(visible, (intersection_left - crop_left, intersection_top - crop_top))
    return crop.resize((512, 512), Image.Resampling.LANCZOS)


def export_images(
    items: list[dict[str, Any]],
    key_locations: dict[str, list[CatalogLocation]],
    addressable_root: Path,
    output_root: Path,
) -> None:
    sources_dir = output_root / "sources"
    drafts_dir = output_root / "drafts"
    sources_dir.mkdir(parents=True, exist_ok=True)
    drafts_dir.mkdir(parents=True, exist_ok=True)
    sprite_cache: dict[tuple[str, str], Image.Image] = {}
    source_paths: dict[str, Path] = {}

    for item in items:
        sprite_guid = item["render_icon_guid"]
        if not sprite_guid:
            continue
        try:
            location = sprite_location(key_locations.get(sprite_guid, []))
            bundle_path = resolve_bundle_for_location(location, key_locations, addressable_root)
            if location is None or bundle_path is None:
                raise LookupError("No physical Addressables bundle was resolved through the catalog dependency key")
            item["render_bundle"] = str(bundle_path.relative_to(addressable_root)).replace("\\", "/")
            image = load_sprite(sprite_guid, bundle_path, sprite_cache)
            source_path = source_paths.get(sprite_guid)
            if source_path is None:
                source_path = sources_dir / f"{sprite_guid}.png"
                image.save(source_path)
                source_paths[sprite_guid] = source_path
            item["source_png"] = str(source_path.relative_to(output_root)).replace("\\", "/")

            identity = item["location_template_guid"] or f"unmatched--{safe_filename(item['prefab_name'])}"
            draft_path = drafts_dir / f"{identity}.png"
            make_draft_crop(image).save(draft_path)
            item["draft_png"] = str(draft_path.relative_to(output_root)).replace("\\", "/")
            item["render_status"] = "exported"
            if not item["native_icon_guid"]:
                item["artwork_status"] = "extractable-render"
        except Exception as exc:
            item["render_status"] = "unresolved"
            item["error"] = repr(exc)
            if not item["native_icon_guid"]:
                item["artwork_status"] = "unresolved-render"


def export_native_icons(
    items: list[dict[str, Any]],
    key_locations: dict[str, list[CatalogLocation]],
    addressable_root: Path,
    output_root: Path,
) -> None:
    icons_dir = output_root / "summon-small-icons"
    icons_dir.mkdir(parents=True, exist_ok=True)
    sprite_cache: dict[tuple[str, str], Image.Image] = {}
    output_paths: dict[str, Path] = {}
    for item in items:
        sprite_guid = item["native_icon_guid"]
        if not sprite_guid:
            continue
        try:
            location = sprite_location(key_locations.get(sprite_guid, []))
            bundle_path = resolve_bundle_for_location(location, key_locations, addressable_root)
            if location is None or bundle_path is None:
                raise LookupError("No physical Addressables bundle was resolved through the catalog dependency key")
            item["native_icon_bundle"] = str(bundle_path.relative_to(addressable_root)).replace("\\", "/")
            image = load_sprite(sprite_guid, bundle_path, sprite_cache)
            output_path = output_paths.get(sprite_guid)
            if output_path is None:
                output_path = icons_dir / f"{sprite_guid}.png"
                image.save(output_path)
                output_paths[sprite_guid] = output_path
            item["native_icon_png"] = str(output_path.relative_to(output_root)).replace("\\", "/")
            item["native_icon_status"] = "exported"
        except Exception as exc:
            item["native_icon_status"] = "unresolved"
            item["native_icon_error"] = repr(exc)


def export_bestiary_images(
    entries: list[dict[str, Any]],
    key_locations: dict[str, list[CatalogLocation]],
    addressable_root: Path,
    output_root: Path,
) -> None:
    portraits_dir = output_root / "bestiary-portraits"
    portraits_dir.mkdir(parents=True, exist_ok=True)
    sprite_cache: dict[tuple[str, str], Image.Image] = {}
    used_names: Counter[str] = Counter()
    for entry in entries:
        sprite_guid = entry["image_guid"]
        if not sprite_guid:
            continue
        try:
            location = sprite_location(key_locations.get(sprite_guid, []))
            bundle_path = resolve_bundle_for_location(location, key_locations, addressable_root)
            if location is None or bundle_path is None:
                raise LookupError("No physical Addressables bundle was resolved through the catalog dependency key")
            entry["image_bundle"] = str(bundle_path.relative_to(addressable_root)).replace("\\", "/")
            image = load_sprite(sprite_guid, bundle_path, sprite_cache)
            base_name = safe_filename(entry["game_object_name"])
            used_names[base_name.lower()] += 1
            suffix = "" if used_names[base_name.lower()] == 1 else f"-{used_names[base_name.lower()]}"
            output_path = portraits_dir / f"{base_name}{suffix}--{sprite_guid[:8]}.png"
            image.save(output_path)
            entry["image_png"] = str(output_path.relative_to(output_root)).replace("\\", "/")
            entry["width"] = image.width
            entry["height"] = image.height
            entry["image_status"] = "exported"
        except Exception as exc:
            entry["image_status"] = "unresolved"
            entry["error"] = repr(exc)


def write_csv(path: Path, items: list[dict[str, Any]]) -> None:
    columns = [
        "ArtworkStatus", "RenderStatus", "PrefabName", "PrefabPath", "ComponentIndex",
        "LocationTemplateGuid", "LocationTemplateMatch", "LocationTemplateKey",
        "NpcTemplateGuid", "NativeIconGuid", "NativeIconStatus", "NativeIconBundle",
        "NativeIconPng", "NativeIconError", "RenderIconGuid", "RenderBundle", "SourcePng",
        "DraftPng", "Error", "LocationTemplateCandidates",
    ]
    field_map = {
        "ArtworkStatus": "artwork_status", "RenderStatus": "render_status",
        "PrefabName": "prefab_name", "PrefabPath": "prefab_path", "ComponentIndex": "component_index",
        "LocationTemplateGuid": "location_template_guid", "LocationTemplateMatch": "location_template_match",
        "LocationTemplateKey": "location_template_key", "NpcTemplateGuid": "npc_template_guid",
        "NativeIconGuid": "native_icon_guid", "NativeIconStatus": "native_icon_status",
        "NativeIconBundle": "native_icon_bundle", "NativeIconPng": "native_icon_png",
        "NativeIconError": "native_icon_error", "RenderIconGuid": "render_icon_guid",
        "RenderBundle": "render_bundle", "SourcePng": "source_png", "DraftPng": "draft_png",
        "Error": "error", "LocationTemplateCandidates": "location_template_candidates",
    }
    with path.open("w", encoding="utf-8-sig", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=columns)
        writer.writeheader()
        for item in items:
            writer.writerow({
                column: " | ".join(item[field_map[column]]) if column == "LocationTemplateCandidates"
                else item[field_map[column]]
                for column in columns
            })


def write_bestiary_csv(path: Path, entries: list[dict[str, Any]]) -> None:
    columns = [
        "GameObjectName", "HierarchyPath", "EntryNameOverride", "EntryNameId",
        "TargetTemplateGuids", "MatchingNpcAttachments", "ImageGuid", "ImageStatus",
        "ImageBundle", "ImagePng", "Width", "Height", "Error",
    ]
    field_map = {
        "GameObjectName": "game_object_name", "HierarchyPath": "hierarchy_path",
        "EntryNameOverride": "entry_name_override", "EntryNameId": "entry_name_id",
        "TargetTemplateGuids": "target_template_guids",
        "MatchingNpcAttachments": "matching_npc_attachments",
        "ImageGuid": "image_guid", "ImageStatus": "image_status", "ImageBundle": "image_bundle",
        "ImagePng": "image_png", "Width": "width", "Height": "height", "Error": "error",
    }
    with path.open("w", encoding="utf-8-sig", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=columns)
        writer.writeheader()
        for entry in entries:
            writer.writerow({
                column: " | ".join(entry[field_map[column]])
                if column in ("TargetTemplateGuids", "MatchingNpcAttachments")
                else entry[field_map[column]]
                for column in columns
            })


def write_contact_sheet(path: Path, output_root: Path, items: list[dict[str, Any]]) -> int:
    entries = [item for item in items if item["render_status"] == "exported" and item["draft_png"]]
    if not entries:
        Image.new("RGBA", (1, 1), (0, 0, 0, 0)).save(path)
        return 0
    thumbnail_size = 160
    cell_width, cell_height, columns = 180, 215, 5
    rows = math.ceil(len(entries) / columns)
    sheet = Image.new("RGBA", (columns * cell_width, rows * cell_height), (26, 23, 22, 255))
    draw = ImageDraw.Draw(sheet)
    font = ImageFont.load_default()
    for index, item in enumerate(entries):
        column, row = index % columns, index // columns
        x, y = column * cell_width, row * cell_height
        draft = Image.open(output_root / item["draft_png"]).convert("RGBA")
        draft.thumbnail((thumbnail_size, thumbnail_size), Image.Resampling.LANCZOS)
        image_x = x + (cell_width - draft.width) // 2
        sheet.alpha_composite(draft, (image_x, y + 4))
        identity = item["location_template_guid"] or "unmatched"
        display_name = item["prefab_name"].removeprefix("Spec_")
        label_lines = textwrap.wrap(
            display_name, width=25, break_long_words=True, max_lines=2, placeholder="..."
        ) + [identity[:8]]
        for line_index, line in enumerate(label_lines):
            draw.text((x + 4, y + 168 + line_index * 12), line, fill=(235, 230, 220, 255), font=font)
    sheet.save(path)
    return len(entries)


def write_native_icon_contact_sheet(path: Path, output_root: Path, items: list[dict[str, Any]]) -> int:
    unique_entries: dict[str, dict[str, Any]] = {}
    for item in items:
        if item["native_icon_status"] == "exported":
            unique_entries.setdefault(item["native_icon_guid"], item)
    entries = sorted(unique_entries.values(), key=lambda item: item["prefab_name"].lower())
    if not entries:
        Image.new("RGBA", (1, 1), (0, 0, 0, 0)).save(path)
        return 0
    thumbnail_size = 128
    cell_width, cell_height, columns = 160, 180, 6
    rows = math.ceil(len(entries) / columns)
    sheet = Image.new("RGBA", (columns * cell_width, rows * cell_height), (26, 23, 22, 255))
    draw = ImageDraw.Draw(sheet)
    font = ImageFont.load_default()
    for index, item in enumerate(entries):
        column, row = index % columns, index // columns
        x, y = column * cell_width, row * cell_height
        icon = Image.open(output_root / item["native_icon_png"]).convert("RGBA")
        icon.thumbnail((thumbnail_size, thumbnail_size), Image.Resampling.LANCZOS)
        sheet.alpha_composite(icon, (x + (cell_width - icon.width) // 2, y + 4))
        display_name = item["prefab_name"].removeprefix("Spec_")
        label_lines = textwrap.wrap(display_name, width=22, max_lines=2, placeholder="...")
        label_lines.append(item["native_icon_guid"][:8])
        for line_index, line in enumerate(label_lines):
            draw.text((x + 4, y + 137 + line_index * 12), line, fill=(235, 230, 220, 255), font=font)
    sheet.save(path)
    return len(entries)


def write_bestiary_contact_sheet(path: Path, output_root: Path, entries: list[dict[str, Any]]) -> int:
    exported = [entry for entry in entries if entry["image_status"] == "exported"]
    if not exported:
        Image.new("RGBA", (1, 1), (0, 0, 0, 0)).save(path)
        return 0
    thumbnail_size = 160
    cell_width, cell_height, columns = 180, 215, 5
    rows = math.ceil(len(exported) / columns)
    sheet = Image.new("RGBA", (columns * cell_width, rows * cell_height), (26, 23, 22, 255))
    draw = ImageDraw.Draw(sheet)
    font = ImageFont.load_default()
    for index, entry in enumerate(exported):
        column, row = index % columns, index // columns
        x, y = column * cell_width, row * cell_height
        portrait = Image.open(output_root / entry["image_png"]).convert("RGBA")
        portrait.thumbnail((thumbnail_size, thumbnail_size), Image.Resampling.LANCZOS)
        sheet.alpha_composite(portrait, (x + (cell_width - portrait.width) // 2, y + 4))
        label_lines = textwrap.wrap(
            entry["game_object_name"], width=25, break_long_words=True, max_lines=2, placeholder="..."
        )
        label_lines.append(f"{entry['width']}x{entry['height']} {entry['image_guid'][:8]}")
        for line_index, line in enumerate(label_lines):
            draw.text((x + 4, y + 168 + line_index * 12), line, fill=(235, 230, 220, 255), font=font)
    sheet.save(path)
    return len(exported)


def main() -> None:
    args = parse_args()
    game_root = args.game_root.resolve()
    output_root = args.output_root.resolve()
    addressable_root = game_root / ADDRESSABLES_RELATIVE
    catalog_path = addressable_root / "catalog.json"
    locations_bundle = addressable_root / "StandaloneWindows64" / LOCATIONS_BUNDLE_NAME
    if not catalog_path.is_file() or not locations_bundle.is_file():
        raise FileNotFoundError("The expected catalog.json or templates.locations asset bundle was not found")

    output_root.mkdir(parents=True, exist_ok=True)
    UnityPy.config.FALLBACK_UNITY_VERSION = UNITY_VERSION
    key_locations, internal_ids, build_hash = read_catalog(catalog_path)
    journal_bundle = bundle_for_catalog_key(JOURNAL_TEMPLATE_KEY, key_locations, addressable_root)
    if journal_bundle is None:
        raise FileNotFoundError(f"Could not resolve {JOURNAL_TEMPLATE_KEY} through catalog.json")

    items, prefab_failures = inventory_npc_attachments(locations_bundle, location_template_index(key_locations))
    export_images(items, key_locations, addressable_root, output_root)
    export_native_icons(items, key_locations, addressable_root, output_root)
    bestiary_entries, bestiary_parse_failures = inventory_bestiary_entries(journal_bundle)
    attachments_by_npc_template: dict[str, list[str]] = defaultdict(list)
    for item in items:
        if item["npc_template_guid"]:
            attachments_by_npc_template[item["npc_template_guid"]].append(item["prefab_name"])
    for entry in bestiary_entries:
        entry["matching_npc_attachments"] = sorted(
            {
                prefab_name
                for target_guid in entry["target_template_guids"]
                for prefab_name in attachments_by_npc_template.get(target_guid, [])
            }
        )
    export_bestiary_images(bestiary_entries, key_locations, addressable_root, output_root)
    render_contact_sheet_count = write_contact_sheet(
        output_root / "contact-sheet-summon-render-drafts.png", output_root, items
    )
    # Retain the original name used by the first version of the exporter.
    write_contact_sheet(output_root / "contact-sheet.png", output_root, items)
    native_contact_sheet_count = write_native_icon_contact_sheet(
        output_root / "contact-sheet-summon-small-icons.png", output_root, items
    )
    bestiary_contact_sheet_count = write_bestiary_contact_sheet(
        output_root / "contact-sheet-bestiary-portraits.png", output_root, bestiary_entries
    )

    classification_counts = Counter(item["artwork_status"] for item in items)
    render_counts = Counter(item["render_status"] for item in items)
    native_icon_counts = Counter(item["native_icon_status"] for item in items)
    payload = {
        "sources": {
            "game_root": str(game_root),
            "catalog": str(ADDRESSABLES_RELATIVE / "catalog.json").replace("\\", "/"),
            "locations_bundle": str(ADDRESSABLES_RELATIVE / "StandaloneWindows64" / LOCATIONS_BUNDLE_NAME).replace("\\", "/"),
            "journal_template_key": JOURNAL_TEMPLATE_KEY,
            "journal_bundle": str(journal_bundle.relative_to(addressable_root)).replace("\\", "/"),
            "catalog_build_hash": build_hash,
            "unity_version_fallback": UNITY_VERSION,
        },
        "counts": {
            "npc_attachment_records": len(items),
            "artwork_status": dict(sorted(classification_counts.items())),
            "render_status": dict(sorted(render_counts.items())),
            "native_icon_status": dict(sorted(native_icon_counts.items())),
            "location_template_matched": sum(item["location_template_match"] == "matched" for item in items),
            "location_template_unmatched": sum(item["location_template_match"] != "matched" for item in items),
            "unique_render_source_sprites": len({item["render_icon_guid"] for item in items if item["source_png"]}),
            "unique_native_icon_sprites": len({item["native_icon_guid"] for item in items if item["native_icon_png"]}),
            "render_contact_sheet_entries": render_contact_sheet_count,
            "native_icon_contact_sheet_entries": native_contact_sheet_count,
            "prefab_parse_failures": len(prefab_failures),
            "catalog_internal_ids": len(internal_ids),
        },
        "prefab_parse_failures": prefab_failures,
        "items": items,
    }
    (output_root / "raised-servant-portrait-manifest.json").write_text(
        json.dumps(payload, indent=2, ensure_ascii=False) + "\n", encoding="utf-8"
    )
    write_csv(output_root / "raised-servant-portrait-manifest.csv", items)

    bestiary_status_counts = Counter(entry["image_status"] for entry in bestiary_entries)
    bestiary_payload = {
        "sources": payload["sources"],
        "counts": {
            "bestiary_entries": len(bestiary_entries),
            "image_status": dict(sorted(bestiary_status_counts.items())),
            "unique_image_sprites": len({entry["image_guid"] for entry in bestiary_entries if entry["image_png"]}),
            "contact_sheet_entries": bestiary_contact_sheet_count,
            "parse_failures": len(bestiary_parse_failures),
        },
        "parse_failures": bestiary_parse_failures,
        "entries": bestiary_entries,
    }
    (output_root / "bestiary-portrait-manifest.json").write_text(
        json.dumps(bestiary_payload, indent=2, ensure_ascii=False) + "\n", encoding="utf-8"
    )
    write_bestiary_csv(output_root / "bestiary-portrait-manifest.csv", bestiary_entries)
    (output_root / "README.txt").write_text(
        "Soul and Service creature-art extraction\n"
        "========================================\n\n"
        "bestiary-portraits/             Full transparent creature renders used by the Bestiary UI.\n"
        "summon-small-icons/             Native small icons assigned to NpcAttachment records.\n"
        "sources/                       Supplemental/legacy renderIcon sources on summon attachments.\n"
        "drafts/                        Automatic 512x512 editing crops made from sources/.\n"
        "contact-sheet-bestiary-portraits.png\n"
        "contact-sheet-summon-small-icons.png\n"
        "contact-sheet-summon-render-drafts.png\n\n"
        "The CSV and JSON manifests map every exported PNG back to its Bestiary entry, NPC target,\n"
        "prefab, LocationTemplate GUID, source sprite GUID, and game asset bundle. Treat exports\n"
        "as references; copy chosen edited assets into the mod's authored runtime asset folder.\n",
        encoding="utf-8",
    )
    print(json.dumps({
        "output_root": str(output_root),
        "summon_assets": payload["counts"],
        "bestiary_assets": bestiary_payload["counts"],
    }, indent=2))


if __name__ == "__main__":
    main()
