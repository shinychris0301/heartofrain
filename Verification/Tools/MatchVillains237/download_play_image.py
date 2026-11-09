"""Resume and verify the official Android image archive after SDK download stalls."""
from pathlib import Path
import datetime
import concurrent.futures
import hashlib
import json
import time
import urllib.request
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[3]
CACHE = ROOT / '.verification-cache/MatchVillains237/GooglePlayImage'
OUT = ROOT / 'Verification/Evidence/MatchVillains237/Setup'
BASE = 'https://dl.google.com/android/repository/sys-img/google_apis_playstore/'
PACKAGE = 'system-images;android-36;google_apis_playstore;x86_64'

def main():
    CACHE.mkdir(parents=True, exist_ok=True)
    xml = urllib.request.urlopen(BASE + 'sys-img2-4.xml', timeout=30).read()
    root = ET.fromstring(xml)
    package = next(p for p in root if p.attrib.get('path') == PACKAGE)
    complete = package.find('archives/archive/complete')
    filename = complete.findtext('url')
    assert filename == 'x86_64-36_r07.zip'
    size, checksum = int(complete.findtext('size')), complete.findtext('checksum')
    archive = CACHE / filename
    (CACHE / 'repository.xml').write_bytes(xml)
    chunk = 32 * 1024 * 1024
    parts = CACHE / 'parts'
    parts.mkdir(exist_ok=True)
    count = (size + chunk - 1) // chunk
    # Retain bytes from the earlier linear transfer rather than throwing them away.
    if archive.exists() and archive.stat().st_size < size:
        with archive.open('rb') as source:
            for index in range(count):
                block = source.read(chunk)
                if not block:
                    break
                part = parts / f'{index:05d}.part'
                if not part.exists():
                    part.write_bytes(block)
    def fetch(index):
        part = parts / f'{index:05d}.part'
        expected = min(chunk, size - index * chunk)
        for attempt in range(12):
            retained = part.stat().st_size if part.exists() else 0
            assert retained <= expected
            if retained == expected:
                return index
            start, end = index * chunk + retained, index * chunk + expected - 1
            try:
                request = urllib.request.Request(BASE + filename, headers={'Range': f'bytes={start}-{end}'})
                with urllib.request.urlopen(request, timeout=35) as response:
                    assert response.status == 206, 'Server did not honor bounded range'
                    assert response.headers['Content-Range'] == f'bytes {start}-{end}/{size}'
                    with part.open('ab') as dest:
                        while block := response.read(1024 * 1024):
                            dest.write(block)
                assert part.stat().st_size == expected
                return index
            except Exception as error:
                print(json.dumps({'part': index, 'retry': attempt + 1, 'reason': str(error)}), flush=True)
                time.sleep(2)
        raise RuntimeError(f'Incomplete archive part {index}')
    if not archive.exists() or archive.stat().st_size != size:
        with concurrent.futures.ThreadPoolExecutor(max_workers=8) as pool:
            futures = [pool.submit(fetch, index) for index in range(count)]
            for finished, future in enumerate(concurrent.futures.as_completed(futures), 1):
                future.result()
                print(json.dumps({'complete_parts': finished, 'total_parts': count, 'percent': round(finished * 100 / count, 1)}), flush=True)
        assembled = CACHE / 'assembled.tmp'
        with assembled.open('wb') as dest:
            for index in range(count):
                with (parts / f'{index:05d}.part').open('rb') as source:
                    while block := source.read(4 * 1024 * 1024):
                        dest.write(block)
        assert assembled.stat().st_size == size
        assembled.replace(archive)
    with archive.open('rb') as source:
        actual = hashlib.file_digest(source, 'sha1').hexdigest()
    assert actual == checksum, 'Official archive checksum mismatch'
    receipt = dict(utc=datetime.datetime.now(datetime.timezone.utc).isoformat(), action='download_official_Google_Play_image', package=PACKAGE, url=BASE + filename, bytes=size, expectedSha1=checksum, actualSha1=actual, verified=True, archive=str(archive))
    (OUT / 'GooglePlayImageDownload.json').write_text(json.dumps(receipt, indent=2), encoding='utf-8')
    print(json.dumps(receipt), flush=True)

if __name__ == '__main__':
    main()
