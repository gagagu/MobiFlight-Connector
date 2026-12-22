# Star Citizen telemetry schema

MobiFlight talks to Star Citizen through the game's local telemetry service (gRPC).
The client code is generated at build time from the proto files of the official
Star Citizen SDK. **The proto files are not part of this repository.** They belong
to Cloud Imperium Games and come with their own licence, the "Star Citizen Developer
Terms and Licence".

## Getting the files

1. Download the SDK that matches the game release you play:
   <https://developers.robertsspaceindustries.com/sc/sdk/5.0.0/download/>
   (or clone <https://github.com/cig-oss/starcitizen-sdk>).
2. Read the licence in the SDK (`LICENSE`).
3. Copy the folder `crates/sc-telemetry-proto/proto/sc` from the SDK into this folder.

Afterwards the layout is:

```
StarCitizen/proto/
├── README.md
└── sc/game/telemetry/v1/
    ├── api.proto
    └── types.proto
```

The build stops with an explanation if the files are missing.

## New game releases

The schema can change with every game release. To follow a release, replace the two
proto files with the ones of the matching SDK and rebuild. MobiFlight reads values by
field path (`vehicle.state.flight.instruments.speed`), not through generated
properties, so new fields show up in the config wizard without any code change.
Fields that a release removes or renames read as 0 and are reported once in the log.

## Open question before this goes upstream

The licence allows free, non-commercial Star Citizen tools, and asks for RSI's written
permission before the materials are used in a "general-purpose product". Whether
MobiFlight counts as one, and whether the proto files may be committed to the
MobiFlight repository, has to be clarified with RSI and the MobiFlight maintainers.
Until then the files stay out of the repository.
