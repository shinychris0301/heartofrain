"""Store a lossless PNG from the recorded Android guest's native RGBA screenshot."""
import hashlib
import io
import struct

from PIL import Image


HEADER = struct.Struct("<IIII")
EXPECTED = (900, 1600, 1, 1)


def encode(pixels):
    width, height, _, _ = EXPECTED
    if len(pixels) != HEADER.size + width * height * 4 or HEADER.unpack_from(pixels) != EXPECTED:
        raise ValueError("Unexpected Android screenshot dimensions or pixel format")
    picture = Image.frombytes("RGBA", (width, height), pixels[HEADER.size:])
    if picture.getchannel("A").getextrema() != (255, 255):
        raise ValueError("Research display contains nonopaque pixels")
    encoded = io.BytesIO()
    picture.convert("RGB").save(encoded, format="PNG", compress_level=3)
    return encoded.getvalue(), dict(native_header_le32=list(EXPECTED), native_bytes=len(pixels),
                                    native_sha256=hashlib.sha256(pixels).hexdigest(),
                                    original_alpha=255)
