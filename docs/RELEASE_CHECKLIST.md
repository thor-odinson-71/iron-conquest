# First release — verification checklist

The 2026-12-30 pre-staging inventory supplied by the developer contained 616
paths, including 294 Unity .meta files, 60 PNGs, 17 MP3s and 7 TTFs.
All 84 current image/audio/font file paths matched the asset manifest
(60 + 17 + 7); seven font assets were also listed. No legacy audio path
appeared. The listed Gitignore excludes the old linux build, recovery scenes,
Library, and local AI-agent folders. No earlier commit was shown.

This is a filename audit, not a scan of all current file contents or a
legal clearance. The source snapshot available for documentation predates
some release changes. Build and play tests are to be run locally.

## Before staging

- [x] Project license split: MIT code / CC BY 4.0 original media.
- [x] Font notices and current audio filenames documented.
- [x] Current asset manifest paths reconcile with supplied inventory.
- [ ] Add actual installed uGUI license and any third-party notices below.
- [ ] Review font-asset distribution/naming: the raw Cinzel Decorative and
      Liberation Sans notices contain Reserved Font Names. Static SDF font
      assets identified in the earlier source snapshot use those family
      names. Confirm whether the separately distributed atlas is a modified
      font under OFL; if so, use a compliant distinct font name without
      breaking Unity references, or obtain written permission. Retain the
      original TTFs and license notices. Do not rename the upstream TTFs.
- [ ] Confirm provenance of all graphics, including
      Assets/img/logos/remaker.png (the path alone does not establish
      whether it is an original or third-party logo).
- [ ] Review ProjectSettings/Packages/com.unity.ai.assistant/Settings.json
      and other project settings for credentials, personal IDs and local paths.
      Do not publish user-specific secrets. The supplied package manifest
      includes preview AI Assistant 2.23.0-pre.2, AI Inference and Pipeline.
      Consider removing editor-only dependencies only after testing; this
      document intentionally does not alter the package manifest.
- [ ] Capture current screenshots, update README and credit them as appropriate.
- [ ] Run preflight, simulation self-test, Unity EditMode tests and fresh builds.
- [ ] Check the actual staged diff, including all .meta files; only then commit.
- [ ] Publish and tag v1.0.0 only after release approval.

## uGUI / TMP notices

The current inventory identifies com.unity.ugui 2.0.0 and imported TMP Essential
Resources. Unity's uGUI documentation specifies Unity Companion License:
https://docs.unity3d.com/Packages/com.unity.ugui@2.0/license/LICENSE.html
https://unity.com/legal/licenses/unity-companion-license

The Companion License permits covered resources to be distributed with
Unity-dependent projects under its conditions. Preserve the actual installed
package notice and any applicable third-party notices under Licenses/Unity/.
Confirm the imported resources are from the covered package. Do not publish
Library/PackageCache itself. Copy notices only, not the engine or package cache.

Example (run from project root, inspect the copied notices):
```bash
mkdir -p Licenses/Unity
cp Library/PackageCache/com.unity.ugui@760fe300c849/LICENSE.md \
   Licenses/Unity/uGUI-LICENSE.md
```

The cache directory was observed in the supplied report; if Unity regenerated
it, locate the current package with `find Library/PackageCache -maxdepth 2 -name LICENSE.md`.
See the official linked Companion License and retain its applicable full terms
and notices with distribution. Local package license contents have not yet
been received. Font guidance:
https://openfontlicense.org/ofl-faq/
https://openfontlicense.org/ofl-reserved-font-names/

## Read-only preflight

```bash
python3 Tools/Release/preflight-release.py
```

The preflight scans proposed Git paths, checks assets against the manifest,
verifies soundtrack hashes, and flags suspicious path names and specific
credential patterns without printing secrets. It does not modify the project
or run Unity. A clean result is not proof that there are no secrets or
third-party obligations.
