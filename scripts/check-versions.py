#!/usr/bin/env python3
"""Fail if project and package versions drift apart."""

import sys
import xml.etree.ElementTree as ET
from pathlib import Path

CSPROJ_FILES = [
    "app/BTCTicker.csproj",
    "core/BTCTicker.Core.csproj",
    "linux/BTCTicker.Linux.csproj",
]
MANIFEST_FILES = [
    "packaging/AppxManifest.x64.xml",
    "packaging/AppxManifest.arm64.xml",
]


def local_name(tag):
    return tag.rsplit("}", 1)[-1]


def read_xml(root, relative):
    path = root / relative
    if not path.is_file():
        raise ValueError(f"{relative}: file not found")
    try:
        return ET.parse(path).getroot()
    except ET.ParseError as error:
        raise ValueError(f"{relative}: invalid XML: {error}") from error


def csproj_version(root, relative):
    for element in read_xml(root, relative).iter():
        if local_name(element.tag) == "Version" and element.text and element.text.strip():
            return element.text.strip()
    raise ValueError(f"{relative}: no non-empty <Version> element")


def manifest_version(root, relative):
    for element in read_xml(root, relative).iter():
        if local_name(element.tag) == "Identity":
            version = (element.get("Version") or "").strip()
            if version:
                parts = version.split(".")
                if len(parts) == 4 and parts[-1] == "0":
                    version = ".".join(parts[:3])
                return version
    raise ValueError(f"{relative}: no Identity Version attribute")


def main(argv):
    root = Path(argv[1]) if len(argv) > 1 else Path(__file__).resolve().parent.parent
    try:
        csproj_versions = []
        for relative in CSPROJ_FILES:
            version = csproj_version(root, relative)
            csproj_versions.append(version)
            print(f"{relative}: {version}")
        manifest_versions = []
        for relative in MANIFEST_FILES:
            version = manifest_version(root, relative)
            manifest_versions.append(version)
            print(f"{relative}: {version}")
    except ValueError as error:
        print(f"ERROR {error}", file=sys.stderr)
        return 1
    unique = set(csproj_versions)
    if len(unique) != 1 or any(version != csproj_versions[0] for version in manifest_versions):
        print("ERROR version mismatch", file=sys.stderr)
        return 1
    print(f"All versions agree: {csproj_versions[0]}")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv))
