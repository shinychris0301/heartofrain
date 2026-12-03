"""Bake a clean plate and isolated prop from each approved Home sprite."""

import gzip
import math
import sys
from collections import deque
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter


ROOT = Path(__file__).resolve().parents[3]
HOME = ROOT / "Unity/Assets/HeartOfTheRain/App/Home"
SIZE = (224, 256)

GIFT = (
    (.15, .271), (.286, .245), (.269, .186), (.294, .144), (.347, .110),
    (.391, .097), (.421, .103), (.456, .126), (.478, .166), (.481, .193), (.531, .193),
    (.557, .135), (.586, .108), (.630, .098), (.675, .111), (.732, .160),
    (.740, .202), (.712, .245), (.85, .270), (.85, .396), (.833, .417),
    (.822, .620), (.184, .620), (.166, .414), (.15, .399),
)
CUP = (
    (.16, .197), (.189, .174), (.296, .177), (.304, .135), (.695, .132),
    (.704, .176), (.803, .17), (.843, .196), (.846, .29), (.75, .406),
    (.655, .441), (.584, .486), (.594, .537), (.65, .566), (.663, .621),
    (.344, .621), (.348, .572), (.414, .529), (.429, .488), (.373, .451),
    (.268, .396), (.169, .292),
)
LEFT_LAUREL = (
    (.127, .354), (.155, .296), (.205, .294), (.231, .365), (.229, .400),
    (.282, .407), (.292, .482), (.343, .489), (.388, .603), (.182, .615),
    (.130, .482),
)
PLAN = (
    (18, 76), (90, 56), (149, 43), (169, 99), (174, 143),
    (112, 159), (50, 159),
)
HAMMER = (
    (71, 76), (97, 39), (120, 26), (124, 28), (132, 25), (135, 23),
    (146, 20), (165, 47), (164, 53), (160, 59), (148, 61), (147, 69),
    (169, 100), (178.5, 110), (187, 120), (195, 130), (203, 140),
    (206, 145), (208, 146), (213, 152), (214, 157), (210, 164),
    (178, 160), (126, 87), (120, 83), (118, 80), (112, 78), (107, 76),
    (101, 78), (87, 94), (83, 91),
)
RED_FLAG = (
    (23, 73), (30, 67), (36, 68), (68, 55), (73, 49), (82, 43),
    (82, 41), (75, 38), (78, 25), (90, 32), (89, 39), (86, 42),
    (88, 46), (95, 44), (100, 45), (103, 50), (100, 55), (98, 55),
    (114, 105), (119, 133), (131, 158), (121, 159), (108, 143),
    (96, 160), (74, 160), (61, 154), (53, 157), (49, 146), (38, 77),
    (35, 76), (33, 79), (27, 79),
)
BLUE_FLAG = (
    (92, 158), (97, 148), (128, 67), (134, 54), (130, 53), (129, 48),
    (132, 44), (137, 45), (142, 47), (146, 43), (142, 39), (143, 33),
    (153, 26), (157, 38), (153, 42), (154, 49), (165, 57), (194, 66),
    (199, 69), (202, 71), (204, 74), (199, 79), (195, 79), (190, 76),
    (187, 80), (176, 150), (175, 157), (167, 154), (152, 159),
    (132, 159), (113, 141), (108, 148), (102, 156),
)
# Radius of each badge's painted arc, in the same source grid as the outlines.
RIM = {"wellworks": (113, 105, 107, 103), "cup": (112, 105, 105, 103), "team": (111, 105, 106, 103)}


def region(points):
    mask = Image.new("L", SIZE)
    ImageDraw.Draw(mask).polygon([(x * SIZE[0], y * SIZE[1]) for x, y in points], fill=255)
    return mask


def warm(pixel):
    r, _, b = pixel
    return r >= 27 and r + 10 >= b


def trophy_paint(pixel):
    r, g, b = pixel
    return warm(pixel) or min(r, g, b) >= 20 and abs(r - b) <= 16


def make_matte(pixels, shapes):
    selected = bytearray(len(pixels))
    for polygon, paint in shapes:
        for i, inside in enumerate(region(polygon).getdata()):
            if inside and paint(pixels[i]):
                selected[i] = 255
    # Join paint gaps, then discard isolated flecks from the nearby rim.
    mask = Image.frombytes("L", SIZE, bytes(selected)).filter(ImageFilter.MaxFilter(3)).filter(ImageFilter.MinFilter(3))
    remaining = set(i for i, value in enumerate(mask.getdata()) if value)
    kept = bytearray(len(pixels))
    width, height = SIZE
    while remaining:
        origin = remaining.pop()
        queue = deque([origin])
        component = [origin]
        while queue:
            i = queue.popleft()
            x, y = i % width, i // width
            for dx, dy in ((0, -1), (0, 1), (-1, 0), (1, 0)):
                nearby = i + dy * width + dx
                if 0 <= x + dx < width and 0 <= y + dy < height and nearby in remaining:
                    remaining.remove(nearby)
                    component.append(nearby)
                    queue.append(nearby)
        if len(component) >= 24:
            for i in component:
                kept[i] = 255
    return Image.frombytes("L", SIZE, bytes(kept)).filter(ImageFilter.GaussianBlur(.50))


def traced_matte(*shapes):
    """Antialias the traced prop, including blue details and gaps in the gold frame."""
    scale = 4
    mask = Image.new("L", tuple(size * scale for size in SIZE))
    draw = ImageDraw.Draw(mask)
    for outline in shapes:
        draw.polygon([(x * scale, y * scale) for x, y in outline], fill=255)
    return mask.resize(SIZE, Image.Resampling.BOX)


def keep_cup_inside_rim(matte, pixels):
    width, height = SIZE
    values = bytearray(matte.tobytes())
    for index in range(len(values)):
        x, y = index % width + .5, index // width + .5
        touches_rim = ((x - 112) / 90) ** 2 + ((y - 105) / 91) ** 2 >= 1
        above_handles = y < 51 and (x < 43 or x > 182)
        r, g, b = pixels[index]
        enamel = y < 145 and b > r + 24 and b > g + 12
        if touches_rim or above_handles or enamel:
            values[index] = 0
    # The crop can detach tiny rim fragments from the handles.
    remaining = set(i for i, alpha in enumerate(values) if alpha >= 10)
    while remaining:
        first = remaining.pop()
        component = [first]
        for i in component:
            for dx, dy in ((0, -1), (0, 1), (-1, 0), (1, 0)):
                x, y = i % width + dx, i // width + dy
                neighbor = y * width + x
                if 0 <= x < width and 0 <= y < height and neighbor in remaining:
                    remaining.remove(neighbor)
                    component.append(neighbor)
        if len(component) < 14:
            for i in component:
                values[i] = 0
    return Image.frombytes("L", SIZE, bytes(values))


def flag_matte(pixels):
    mask = bytearray(traced_matte(RED_FLAG, BLUE_FLAG).tobytes())
    width, height = SIZE
    for y in range(44, 58):
        for x in range(68, 166):
            in_left_cord = 68 <= x <= 84 and y < 56 - .33 * (x - 68)
            in_right_cord = 145 <= x <= 165 and y < 50 + .41 * (x - 145)
            i = y * width + x
            r, g, b = pixels[i]
            if (in_left_cord or in_right_cord) and b > r + 18 and b > g + 9:
                mask[i] = 0
    return Image.frombytes("L", (width, height), bytes(mask))


def ribbon_height(event, x):
    center = {"daily": .617, "cup": .614, "team": .621, "wellworks": .621}[event]
    return center + .030 * ((x - .5) / .5) ** 4


def restrict_prop(mask, event):
    """Keep the original foreground ribbon out of both generated layers."""
    width, height = SIZE
    values = bytearray(mask.tobytes())
    for y in range(height):
        for x in range(width):
            if (y + .5) / height >= ribbon_height(event, (x + .5) / width):
                values[y * width + x] = 0
    return Image.frombytes("L", SIZE, bytes(values))


def backing_mask(matte, event, pixels):
    # Include the partially covered pixels and the painted shadow right around
    # the prop. The extra pixels belong to the clean plate, not the moving art.
    core = matte.point(lambda alpha: 255 if alpha >= 10 else 0)
    if event != "daily":
        # The exposed blue bevel and gold rim belong to the approved plate.
        # Clear the prop and its antialiased edge without repainting a halo
        # of surrounding artwork when the animation starts.
        # Thin trophy handles and flag poles need more coverage after uGUI downsamples them.
        edge = bytearray(core.filter(ImageFilter.MaxFilter(3 if event == "wellworks" else 7)).tobytes())
        shadow = core.filter(ImageFilter.MaxFilter(19)).filter(ImageFilter.GaussianBlur(2.4)).tobytes()
        width, height = SIZE
        rx, ry, rw, rh = RIM[event]
        for i, original in enumerate(matte.tobytes()):
            if original >= 10:
                continue
            x, y = i % width + .5, i // width + .5
            r, _, b = pixels[i]
            # Clear cast shadows on the enamel. Fade the correction before the
            # exposed bevel so the shadow halo cannot repaint its highlights.
            radius = math.hypot((x - rx) / rw, (y - ry) / rh)
            if event == "cup" and (radius > .85 or y <= 63 and (x <= 46 or x >= 184)):
                # The dark blue bevel beyond the handles is visible in the approved badge.
                edge[i] = 0
                continue
            interior = max(0, min(1, (.895 - radius) / .060))
            edge[i] = max(edge[i], round(shadow[i] * interior))
            # The right trophy handle reaches closer to its rim than the left.
            if event == "cup" and x > 112:
                rim = ((x - 112) / 94) ** 2 + ((y - 105) / 96) ** 2 >= 1
            else:
                rim = ((x / width - .5) / .411) ** 2 + ((y / height - .420) / .351) ** 2 > .88
            if event == "team":
                # The upper finial and outer pole cap sit against the bevel.
                finial = 149 <= x <= 158 and 24 <= y <= 37
                cap = 197 <= x < 203 and 68 <= y <= 78
                rim = rim and not (finial or cap)
            if rim and r > 110 and r > b + 35:
                edge[i] = 0
        return restrict_prop(Image.frombytes("L", SIZE, bytes(edge)), event)
    outer = core.filter(ImageFilter.MaxFilter(11)).filter(ImageFilter.GaussianBlur(1.0))
    inner = core.filter(ImageFilter.MaxFilter(7))
    shadow = core.filter(ImageFilter.MaxFilter(17)).filter(ImageFilter.GaussianBlur(1.5))
    width, height = SIZE
    coverage = bytearray(max(a, b) for a, b in zip(inner.tobytes(), outer.tobytes()))
    for i, alpha in enumerate(shadow.tobytes()):
        x, y = (i % width + .5) / width, (i // width + .5) / height
        # Clear cast shadows on the blue enamel. Keep the extra coverage
        # away from the raised rim, where it could erase stationary highlights.
        if ((x - .5) / .411) ** 2 + ((y - .420) / .351) ** 2 < 1:
            coverage[i] = max(coverage[i], alpha)
    silhouette = matte.tobytes()
    for x in range(width):
        # Find the bright top of the original ribbon near the traced curve.
        # Protect its bevel from the shadow halo, including subpixel edges.
        boundary = int(ribbon_height(event, (x + .5) / width) * height)
        for y in range(boundary - 5, boundary + 2):
            i = y * width + x
            r, g, b = pixels[i]
            if silhouette[i] < 10 and r >= 215 and g >= 192 and b >= 164:
                for row in range(y - 1, boundary + 2):
                    target = row * width + x
                    if silhouette[target] < 10:
                        coverage[target] = 0
                break
    return restrict_prop(Image.frombytes("L", SIZE, bytes(coverage)), event)


def sample_rim(pixels, erase, event, x, y):
    """Continue an occluded rim arc from its exposed rows on the same badge."""
    width, height = SIZE
    cx, cy, rx, ry = RIM[event]

    def row_width(row):
        return math.sqrt(max(.01, 1 - ((row + .5 - cy) / ry) ** 2))

    position = (x + .5 - cx) / row_width(y)
    samples = []
    for direction in (-1, 1):
        for distance in range(1, 32):
            row = y + direction * distance
            if not 0 <= row < height:
                break
            column = cx + position * row_width(row) - .5
            left = math.floor(column)
            if not 0 <= left < width - 1 or (row + .5) / height >= ribbon_height(event, (column + .5) / width):
                continue
            index = row * width + left
            if erase[index] >= 10 or erase[index + 1] >= 10:
                continue
            fraction = column - left
            rgb = [a + (b - a) * fraction for a, b in zip(pixels[index], pixels[index + 1])]
            samples.append((1 / distance, rgb))
            break
    if not samples:
        return None
    weight = sum(weight for weight, _ in samples)
    return [sum(weight * rgb[channel] for weight, rgb in samples) / weight for channel in range(3)]


def clean_field(pixels, erase, matte, event):
    """Interpolate smooth lighting corrections from the visible blue enamel."""
    width, height = SIZE
    baselines = [
        (2, round(94 - 86 * y / height), round(188 - 171 * y / height))
        for y in range(height)
    ]
    confidence = bytearray(width * height)
    corrections = [bytearray(width * height) for _ in range(3)]
    for y in range(height):
        row = y * width
        vertical = y / (height - 1)
        for x in range(width):
            r, g, b = pixels[row + x]
            horizontal = (x / (width - 1) - .50) / .425
            if (horizontal * horizontal + ((vertical - .419) / .365) ** 2 < .98
                    and erase[row + x] == 0 and b >= r + 27 and b >= g + 15
                    and 23 <= g <= 112 and b < 212):
                confidence[row + x] = 255
                for channel, actual, base in zip(corrections, (r, g, b), baselines[y]):
                    channel[row + x] = max(0, min(255, 128 + actual - base))

    def smooth(data):
        return Image.frombytes("L", SIZE, bytes(data)).filter(ImageFilter.GaussianBlur(13)).tobytes()

    weights = smooth(confidence)
    channels = [smooth(data) for data in corrections]
    clean = bytearray(width * height * 3)
    near_prop = Image.frombytes("L", SIZE, matte).filter(ImageFilter.MaxFilter(7)).tobytes()
    for index, (r, g, b) in enumerate(pixels):
        x, y = index % width, index // width
        weight = weights[index]
        if weight:
            blend = min(1, weight / 32)
            rgb = [
                max(0, min(255, round(base + blend * (255 * channel[index] / weight - 128))))
                for base, channel in zip(baselines[y], channels)
            ]
        else:
            rgb = baselines[y]
        edge = ((x / width - .5) / .411) ** 2 + ((y / height - .420) / .351) ** 2
        rim = edge > .88 and near_prop[index] < 10 and r > 110 and r > b + 35
        if erase[index] == 0 or rim:
            rgb = (r, g, b)
        elif event != "daily" and erase[index] >= 10:
            cx, cy, rx, ry = RIM[event]
            distance = math.hypot((x + .5 - cx) / rx, (y + .5 - cy) / ry)
            blend = max(0, min(1, (distance - .85) / .075))
            if blend:
                continuation = sample_rim(pixels, erase, event, x, y)
                if continuation:
                    rgb = [round(a + (b - a) * blend) for a, b in zip(rgb, continuation)]
        clean[3 * index:3 * index + 3] = bytes(rgb)
    return clean


def pack_layers(pixels, matte, erase, clean):
    width, height = SIZE
    result = bytearray(width * 2 * height * 4)
    for y in range(height):
        for x in range(width):
            source = y * width + x
            backing = clean[3 * source:3 * source + 3]
            alpha = matte[source]
            plate = ((height - 1 - y) * width * 2 + x) * 4
            prop = plate + width * 4
            result[plate:plate + 4] = bytes((*backing, erase[source]))
            # Recover straight-alpha foreground color at the edges without
            # carrying the original blue field into the rotated image.
            if alpha:
                alpha01 = alpha / 255
                color = (round(max(0, min(255, (c - old * (1 - alpha01)) / alpha01)))
                         for c, old in zip(pixels[source], backing))
            else:
                color = pixels[source]
            result[prop:prop + 4] = bytes((*color, alpha))
    return bytes(result)


def main():
    assets = {
        "daily": "R4_Daily",
        "wellworks": "R4_Wellworks",
        "cup": "R4_Cup",
        "team": "R4_Team",
    }
    for event in sys.argv[1:] or assets:
        name = assets[event]
        with Image.open(HOME / "Art" / (name + ".png")) as source:
            pixels = list(source.convert("RGB").resize(SIZE, Image.Resampling.LANCZOS).getdata())
        if event == "wellworks":
            mask = traced_matte(PLAN, HAMMER)
        elif event == "team":
            mask = flag_matte(pixels)
        elif event == "cup":
            right_laurel = tuple((1 - x, y) for x, y in LEFT_LAUREL)
            mask = keep_cup_inside_rim(make_matte(pixels, ((CUP, trophy_paint), (LEFT_LAUREL, warm), (right_laurel, warm))), pixels)
        else:
            mask = make_matte(pixels, ((GIFT, warm),))
        mask = restrict_prop(mask, event)
        matte = mask.tobytes()
        erase = backing_mask(mask, event, pixels).tobytes()
        clean = clean_field(pixels, erase, matte, event)
        target = HOME / "Resources" / ("HomeEventMatte_" + event + ".bytes")
        target.write_bytes(gzip.compress(pack_layers(pixels, matte, erase, clean), mtime=0))


if __name__ == "__main__":
    main()
