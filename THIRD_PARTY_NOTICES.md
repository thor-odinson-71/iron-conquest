# Third-party notices — Iron Conquest

The project's original source code is MIT; original media are CC BY 4.0
where licensable rights exist. Neither grant extends to third-party material.
See LICENSE_SCOPE.md and MEDIA_LICENSE.md.

## Fonts
Cinzel, Cinzel Decorative, Cormorant Garamond, EB Garamond, Montagu Slab and
Liberation Sans identify SIL OFL 1.1 in the installed TTF name metadata supplied
by the developer. Upstream notices and complete license texts are included
in Licenses/Fonts/. The installed Liberation Sans notice also exists in
Assets/TextMesh Pro/Fonts/LiberationSans - OFL.txt.

The Montagu Slab installed copyright year differs from the current upstream
notice; both are documented in Licenses/Fonts/SOURCES.md. The metadata
comparison is not a binary provenance or derivative-font audit. In particular
review the TMP font assets, atlases and reserved font name provisions.

## Original media
The seven Crown & Compass instrumentals and ten replacement SFX were
generated for Iron Conquest with OpenAI Sound and edited for Unity.
The developer accepted the replacement effects and soundtrack in play.
No existing recordings or melodies were supplied as references.
See Tools/Release/soundtrack.json and ASSET_MANIFEST.csv.

OpenAI's European terms describe output ownership between the user and
OpenAI subject to applicable law. Outputs may not be unique. This is not a
guarantee of exclusive copyright or a grant of any third-party rights.
https://openai.com/policies/eu-terms-of-use/

## Historical music and sound effects — not distributed
The earlier recordings and effects are retained in the credits and manifest
as historic provenance only.

- JuliusH and Nesrality recordings were sourced from Pixabay. Raw redistribution
  is not authorized by Iron Conquest. See https://pixabay.com/service/terms/
  and https://pixabay.com/service/license-summary/.
- Four freesound_community recordings appear to correspond to the US Army
  Old Guard Fife and Drum Corps album Celebrating 50 Years. Identification of
  a similar public domain recording is not proof of the particular master or
  worldwide rights. See Licenses/MUSIC_REVIEW.md.
- Historical effects include the Freesound sample 217482 by abstraktgeneriert
  (secondary CC0 identification, original page not verified) and a hover
  effect tagged Francisco Julio Rayol Santos. Other renamed historical effects
  could not be reliably attributed.

The developer's final audio inventory shows only the seven new tracks and
ten new effects, with no old named source recordings. Keep legacy backups,
recovery scenes and pre-replacement builds outside the public repository.
Check actual staged files before the initial commit.

## Unity and other dependencies
The Unity editor, engine, package dependencies and TextMesh Pro resources
are not licensed by Isle of Byte. The package manifest and lock file identify
dependencies; installations are subject to their own terms. In particular,
Assets/TextMesh Pro contains imported Unity files (shaders, settings, font
assets and other resources); inspect the applicable package and asset
redistribution terms before publishing these source copies, and keep notices.
Do not include Unity's editor, Library/PackageCache or older compiled builds
in the source repository.

## Release status
- Project license selection: confirmed by developer (2026-12-30).
- Audio replacement and audition: accepted by developer.
- Audio filenames: checked against supplied local inventory.
- Font TTF metadata: reviewed against supplied output; Montagu notice addressed.
- Still to verify: exact staged file inventory, derived fonts / reserved names,
  Unity/TMP and any other third-party asset redistribution permissions,
  absence of secrets and legacy binaries in the initial commit.
- No public repository or release is created by this documentation package.

## RS-03.4 inventory review
The developer's pre-staging inventory reconciles with the current media
manifest. Unity uGUI 2.0 uses the Unity Companion License; imported essential
resources are not re-licensed. Retain the actual package copyright, license
and any applicable third-party notices under Licenses/Unity (see
docs/RELEASE_CHECKLIST.md). The installed notice content, font-asset naming,
provenance of each graphic and private settings still require local verification.
