"""Relevé 2D sur la seule prise Nez.mp4 (640 × 800, 30 images/s).

Ce script utilise FFmpeg, FFprobe, NumPy et SciPy.
Lancer « python relever.py chemin/vers/Nez.mp4 » depuis le dossier du script.
La vidéo est lue en mémoire. Aucun fichier image intermédiaire.
"""
from pathlib import Path
import argparse
import csv
import json
import subprocess

import numpy as np
from scipy import ndimage as ndi

SOURCE = Path("Nez.mp4")
OUT = Path(__file__).with_name("courbes.csv")
FPS = 30


def frames(path):
    info = subprocess.check_output([
        "ffprobe", "-v", "error", "-select_streams", "v:0",
        "-show_entries", "stream=width,height,avg_frame_rate", "-of", "json", str(path),
    ])
    stream = json.loads(info)["streams"][0]
    if (stream["width"], stream["height"], stream["avg_frame_rate"]) != (640, 800, "30/1"):
        raise ValueError("Seule la prise 640 × 800 à 30 images/s est étalonnée.")
    command = [
        "ffmpeg", "-v", "error", "-threads", "1", "-i", str(path),
        "-filter_threads", "1", "-an", "-pix_fmt", "gray", "-f", "rawvideo", "-",
    ]
    with subprocess.Popen(command, stdout=subprocess.PIPE) as process:
        while (raw := process.stdout.read(640 * 800)):
            yield np.frombuffer(raw, dtype=np.uint8).reshape(800, 640)
        if process.wait() != 0:
            raise RuntimeError("Échec de lecture ffmpeg")


def nostrils(frame):
    """Cherche les deux ombres des narines, séparées de 50 ± 5 pixels."""
    crop = frame[420:515, 177:430].astype(float)
    contrast = ndi.gaussian_filter(crop, 3) - crop
    score = ndi.gaussian_filter(contrast, (1, 3))
    score[:10] = 0
    score[-10:] = 0
    pair = score[:, :-50] + ndi.maximum_filter(score[:, 50:], size=(17, 11))
    y, x = np.unravel_index(pair.argmax(), pair.shape)
    search = score[y - 8:y + 9, x + 45:x + 56]
    dy, dx = np.unravel_index(search.argmax(), search.shape)
    return 177 + x + (45 + dx) / 2, 420 + y + (dy - 8) / 2


def glints(frame, x, y):
    """Le grand reflet de chaque pupille sert de repère entre deux clignements."""
    features = []
    for dx in (-80, 80):
        z = frame[y - 130:y - 65, x + dx - 36:x + dx + 36].astype(float)
        score = z - ndi.uniform_filter(z, 13)
        labels, _ = ndi.label((z > 217) & (score > 134))
        sizes = np.bincount(labels.ravel(), minlength=2)[1:]
        if sizes.max() < 5:
            features.extend([np.nan, np.nan])
        else:
            yy, xx = ndi.center_of_mass(labels == 1 + sizes.argmax())
            features.extend((x + dx - 36 + xx, y - 130 + yy))
    return features


def fill_gaps(seq):
    for col in seq.T:
        ns = np.arange(len(col))
        valid = np.isfinite(col)
        col[:] = np.interp(ns, ns[valid], col[valid])
    return seq


def irises(frame, positions):
    """Hauteur moyenne des zones sombres visibles, iris et cils confondus."""
    values = []
    for x, y in np.rint(positions).astype(int).reshape(2, 2):
        stripe = frame[y - 12:y + 30, x - 6:x + 19]
        values.append((stripe < 114).sum() / stripe.shape[1])
    return values


def aperture(frame, x, y):
    """Distance entre lèvres internes, dents comprises, à proximité de l'axe."""
    crop = frame[y + 25:y + 111, x - 5:x + 6]
    dark = crop < 86
    top = dark.argmax(0)
    bottom = len(dark) - 1 - dark[::-1].argmax(0)
    direct = np.median(bottom - top) - 1
    # Les dents et la langue peuvent masquer la ligne sombre de la lèvre basse.
    # Combler les espaces courts entre deux minima, sans aller au pli du menton.
    crop = frame[y + 30:y + 108, x - 8:x + 9].astype(float)
    z = ndi.gaussian_filter1d(crop, 1.3, axis=1)
    first = (z < 92).argmax(0)
    below = np.arange(len(z))[:, None] >= first[None, :]
    soft = np.pad((z < 113) & below, ((10, 10), (0, 0)))
    joined = ndi.binary_closing(soft, np.ones((11, 1)))[10:-10]
    last = (below & ~joined).argmax(0) - 1
    alternate = np.median(last - first) - 2
    value = max(direct, alternate, 0)
    return 0 if value <= 1 else value


def corners(frame, x, y):
    """Mesure la largeur projetée de la fente et la hauteur de ses deux côtés."""
    crop = frame[y + 25:y + 81, x - 107:x + 108].astype(float)
    mask = ndi.binary_closing(crop.min(0) < 108, np.ones(11))
    labels, _ = ndi.label(mask)
    if labels[107] == 0:
        raise ValueError("Centre des lèvres introuvable")
    xs = np.flatnonzero(labels == labels[107])
    lo, hi = xs.min(), xs.max()
    crop = frame[y + 18:y + 77, x - 107:x + 108].astype(float)
    density = np.maximum(116 - crop, 0)
    levels = np.sum(density * np.arange(18, 77)[:, None], 0) / (density.sum(0) + 1e-6)
    return hi - lo, np.median(levels[lo + 6:lo + 12]), np.median(levels[hi - 11:hi - 5])


def measure(path):
    collection = []
    regions = []
    for frame in frames(path):
        nx, ny = nostrils(frame)
        x, y = round(nx), round(ny)
        collection.append([
            nx, ny, aperture(frame, x, y), *corners(frame, x, y), *glints(frame, x, y),
        ])
        # Ne conserver que la bande des yeux, pour la seconde passe.
        regions.append(frame[298:466].copy())
    if len(collection) != 173:
        raise ValueError(f"173 images attendues, {len(collection)} images lues")
    raw = np.asarray(collection)
    nx, ny, opening, width, right, left = raw[:, :6].T
    gl = fill_gaps(raw[:, 6:])
    x1, y1, x2, y2 = gl.T
    slope = ndi.gaussian_filter1d((y2 - y1) / (x2 - x1), 1)
    iris_r, iris_l = np.asarray([
        irises(region, positions - [0, 298, 0, 298]) for region, positions in zip(regions, gl)
    ]).T
    # Repère anatomique. L'œil gauche d'Alma est à droite de l'écran.
    blink_l = ((34 - iris_l) / (34 - 9)).clip(0, 1)
    blink_r = ((32.5 - iris_r) / (32.5 - 8)).clip(0, 1)
    jaw = opening / opening.max()
    # Largeur rapportée à l'écart des reflets pour limiter l'effet de la perspective.
    width_rel = width / np.hypot(x2 - x1, y2 - y1)
    width_rel = ndi.gaussian_filter1d(width_rel, 0.55)
    width_n = (width_rel - width_rel.min()) / np.ptp(width_rel)
    rounding = ((1.06 - width_rel) / (1.06 - width_rel.min())).clip(0, 1)
    # Compensation du roulis et du léger abaissement des commissures en parole.
    right = right + slope * (width / 2 - 8)
    left = left - slope * (width / 2 - 8)
    lift = 50 - (left + right) / 2 + 0.17 * opening
    smile = ndi.gaussian_filter1d(lift, 0.85).clip(0, 17) / 17
    asym = ndi.gaussian_filter1d(right - left, 1.1).clip(-10, 10) / 10
    return dict(
        frame=np.arange(len(raw)),
        t=np.arange(len(raw)) / FPS,
        jaw_open=jaw,
        lip_width=width_n,
        rounding=rounding,
        smile=smile,
        asymmetry=asym,
        blink_L=blink_l,
        blink_R=blink_r,
        nose_x_px=nx,
        nose_y_px=ny,
        roll_deg=np.degrees(np.arctan(slope)),
        aperture_px=opening,
        width_px=width,
    )


def verify(curves):
    """Repères relevés visuellement sur les images originales, numérotées depuis 0."""
    rows = np.column_stack(list(curves.values()))
    assert rows.shape == (173, 14) and np.isfinite(rows).all()
    for name in ("jaw_open", "lip_width", "rounding", "smile", "blink_L", "blink_R"):
        assert np.all((curves[name] >= 0) & (curves[name] <= 1)), name
    assert np.all(np.abs(curves["asymmetry"]) <= 1)
    for name in ("nose_x_px", "nose_y_px"):
        assert np.max(np.abs(np.diff(curves[name]))) < 10, name
    # Ouverture verticale et largeur projetée, en pixels.
    samples = [
        (0, 0, 166), (16, 8, 166), (30, 49, 170), (31, 45, 168), (59, 19, 155),
        (64, 18, 126), (79, 0, 180), (104, 44, 171), (115, 11, 166), (117, 16, 166),
        (141, 18, 194), (151, 0, 176), (172, 0, 171),
    ]
    for i, aperture_expected, width_expected in samples:
        assert abs(curves["aperture_px"][i] - aperture_expected) <= 4, i
        assert abs(curves["width_px"][i] - width_expected) <= 9, i
    for name in ("blink_L", "blink_R"):
        assert np.all(curves[name][[14, 79, 151]] > 0.95)
        assert np.all(curves[name][[0, 30, 31, 59, 64, 104, 115, 117, 141, 172]] < 0.1)
    assert curves["asymmetry"][0] > 0.6
    assert curves["smile"][79] > 0.6
    assert curves["rounding"][64] > 0.8
    assert curves["jaw_open"][31] > 0.8


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", nargs="?", type=Path, default=SOURCE)
    args = parser.parse_args()
    curves = measure(args.source)
    verify(curves)
    with OUT.open("w", encoding="utf-8", newline="") as dest:
        writer = csv.writer(dest, lineterminator="\n")
        writer.writerow(curves.keys())
        for row in zip(*curves.values()):
            writer.writerow([int(row[0]), *[round(v, 5) for v in row[1:]]])
    print(f"{len(curves['frame'])} images vérifiées et enregistrées dans {OUT.name}")


if __name__ == "__main__":
    main()
