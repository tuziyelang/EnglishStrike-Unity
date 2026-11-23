#!/usr/bin/env python3
import sys
import xml.etree.ElementTree as ET
root = ET.parse(sys.argv[1]).getroot()
failed = int(root.attrib.get('failed', '0'))
passed = int(root.attrib.get('passed', '0'))
print(f'Unity tests: passed={passed}, failed={failed}, result={root.attrib.get("result")}')
if failed or passed == 0 or root.attrib.get('result') not in ('Passed', 'Success'):
    raise SystemExit(1)
