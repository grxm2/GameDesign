"""Restore the swatch names used by the GramG preview in the open Maya scene."""

import re

from maya import cmds


SWATCH = re.compile(r'(M_[0-9A-F]{6})(?:_\d{2})?(_emit|_veil|_wind)?$')


def restore_shading_groups():
    renamed = 0
    for group in sorted(cmds.ls(type='shadingEngine') or []):
        materials = cmds.listConnections(group + '.surfaceShader', source=True, destination=False) or []
        if not materials:
            continue
        name = materials[0].rsplit(':', 1)[-1]
        match = SWATCH.fullmatch(name)
        if not match or group == name + 'SG':
            continue
        prefix, effect = match.group(1), match.group(2) or ''
        target = name + 'SG'
        serial = 2
        while cmds.objExists(target) and target != group:
            target = f'{prefix}_{serial:02}{effect}SG'
            serial += 1
        if target != group:
            cmds.rename(group, ':' + target)
            renamed += 1
    return renamed


if __name__ == '__main__':
    print(f'GramG shading groups renamed: {restore_shading_groups()}')
