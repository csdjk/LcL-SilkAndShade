"""Build a smaller phone payload directly from the same Unity WebGL release."""
import struct

import UnityPy


def mobile_bundle(source):
    bundle, = UnityPy.load(source).files.values()
    changed = 0
    for obj in bundle.get_objects():
        if obj.type.name != "Texture2D":
            continue
        texture = obj.read()
        if texture.m_Name != "MainTex" or texture.m_Width < 2048:
            continue
        # Keep Unity's filtered mip chain verbatim, including alpha and colour space.
        width, height = texture.m_Width, texture.m_Height
        if (texture.m_TextureFormat != 4 or texture.m_MipCount < 2
                or texture.m_StreamData.size or len(texture.image_data) <= width * height * 4):
            raise ValueError("Expected inline RGBA32 mip chain for MainTex")
        texture.image_data = texture.image_data[width * height * 4:]
        texture.m_CompleteImageSize = len(texture.image_data)
        texture.m_Width, texture.m_Height = width // 2, height // 2
        texture.m_MipCount -= 1
        texture.save()
        changed += 1
    if not changed:
        raise ValueError("No mobile textures found, check the Unity export")
    return bundle.save(packer="lz4")


def mobile_data(source):
    # UnityWebData directory entries hold absolute offsets. Preserve all other files.
    end, = struct.unpack_from("<I", source, 16)
    header = bytearray(source[:end])
    payload = bytearray()
    pos, found = 20, False
    while pos < end:
        offset, size, length = struct.unpack_from("<III", source, pos)
        name = source[pos + 12:pos + 12 + length]
        chunk = source[offset:offset + size]
        if len(chunk) != size:
            raise ValueError("Truncated UnityWebData entry")
        if name == b"data.unity3d":
            chunk = mobile_bundle(chunk)
            found = True
        struct.pack_into("<II", header, pos, end + len(payload), len(chunk))
        payload.extend(chunk)
        pos += 12 + length
    if pos != end or not found:
        raise ValueError("Invalid UnityWebData directory")
    return bytes(header + payload)
