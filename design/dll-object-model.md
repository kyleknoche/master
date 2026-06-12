# Studio++ DLL Object Model

This is a discussion artifact, not production implementation.

## Working Definition

A **DLL Object** is a loadable studio capability that can participate in an audio-object relationship.

It may be:

- a processor that changes audio,
- an analyzer that reads audio and produces compatibility evidence,
- a provider that exposes sounds, stems, loops, or generated material,
- or a planner that proposes transformations needed to make two audio objects work together.

In Studio++ language, a DLL object should feel like a **studio module**: it has inputs, outputs, declared capabilities, compatibility constraints, and OML relationships.

## Core Categories

### Processor DLL

Changes audio.

Common examples:

- EQ
- Reverb
- Compressor

Typical relationships:

- `ShapesToneOf`
- `AddsSpaceTo`
- `ControlsDynamicsOf`
- `PreparesForMatch`

### Analyzer DLL

Inspects audio and produces evidence.

Examples:

- BPM Detector
- Key Detector
- Conflict Detector

Typical relationships:

- `Analyzes`
- `DetectsTempoOf`
- `DetectsKeyOf`
- `ConflictsWith`
- `ProducesCompatibilityEvidenceFor`

### Matcher DLL

Finds compatible assets or objects.

Examples:

- Bridge Finder
- Transition Finder
- Stem Matcher

Typical relationships:

- `FindsCandidateFor`
- `ProvidesBridgeFor`
- `SuggestsReplacementFor`
- `RanksCandidatesFor`

### Planner DLL

Turns a likely match into a proposed transformation.

Examples:

- Transformation Planner
- Arrangement Adapter
- Mix Fit Planner

Typical relationships:

- `TransformsToFit`
- `SuggestsTransposeFor`
- `SuggestsTimeStretchFor`
- `PlansGainFor`

### Provider DLL

Exposes sounds or candidate material.

Examples:

- Sample Library Adapter
- Local Stem Catalog
- VST Instrument Wrapper

Typical relationships:

- `ProvidesAsset`
- `SuppliesCandidateFor`
- `ExposesPresetFor`

## UML-Style Class Sketch

```text
class AudioAsset {
    id
    name
    assetType
    bpm
    musicalKey
    lengthBars
    tags
    rightsProfile
    origin
}

class AudioObject {
    id
    displayName
    role
    asset: AudioAsset?
    needs: MatchRequest?
}

class DllObject {
    id
    displayName
    dllPath
    category
    capabilities
    inputPorts
    outputPorts
    compatibilityRules
}

enum DllObjectCategory {
    Processor
    Analyzer
    Matcher
    Planner
    Provider
}

class MatchRequest {
    id
    requestingObject
    need
    bpmRange
    compatibleKeys
    lengthRangeBars
    energy
    vocalPolicy
    rightsRequirement
}

class MatchCandidate {
    id
    request
    candidateObject
    suppliedBy: DllObject?
    evidence
    score
    reason
}

class AcceptedMatch {
    id
    request
    candidate
    relationshipType
    score
    acceptedAt
    transformationPlan
}

class TransformationPlan {
    transposeSemitones
    timeStretchRatio
    gainDb
    trimStart
    trimEnd
}

class OmlRelationship {
    id
    relationshipType
    sourceObject
    targetObject
    confidence
    transform
    createdFromMatch
}
```

## UML-Style Relationship Sketch

```text
AudioObject 1 --> 0..1 AudioAsset
AudioObject 1 --> 0..1 MatchRequest
MatchRequest 1 --> 0..* MatchCandidate
MatchCandidate 1 --> 1 AudioObject : candidateObject
MatchCandidate 0..1 --> 1 DllObject : suppliedBy
AcceptedMatch 1 --> 1 MatchRequest
AcceptedMatch 1 --> 1 MatchCandidate
AcceptedMatch 1 --> 1 TransformationPlan
AcceptedMatch 1 --> 1 OmlRelationship
DllObject 1 --> 0..* OmlRelationship : creates/evidences/plans
```

## Three Common DLL Objects

### EQ Module

Category: `Processor`

Purpose: shape tone so the candidate fits the requesting object.

Ports:

- input: audio
- output: processed audio
- output: tone profile

OML relationships:

- `ShapesToneOf`
- `CarvesSpaceFor`
- `PreparesForMatch`

### Reverb Module

Category: `Processor`

Purpose: place an object in a compatible room or shared space.

Ports:

- input: dry audio
- input: room profile
- output: wet audio

OML relationships:

- `AddsSpaceTo`
- `ProvidesRoomToneFor`
- `BlendsWith`

### Compressor Module

Category: `Processor`

Purpose: stabilize dynamics before auditioning or matching.

Ports:

- input: dynamic audio
- output: controlled audio
- output: dynamics report

OML relationships:

- `ControlsDynamicsOf`
- `StabilizesLevelFor`
- `PreparesForMatch`

## Three Unique DLL Objects

### Bridge Finder

Category: `Matcher`

Purpose: find audio that can connect or replace a song section.

Ports:

- input: match request
- input: asset catalog
- output: ranked candidates

OML relationships:

- `FindsCandidateFor`
- `ProvidesBridgeFor`
- `RanksCandidatesFor`

### Conflict Detector

Category: `Analyzer`

Purpose: detect musical or mix conflicts between two objects.

Ports:

- input: source object
- input: candidate object
- output: conflict evidence

OML relationships:

- `ConflictsWith`
- `MasksFrequencyOf`
- `CrowdsRhythmOf`

### Transformation Planner

Category: `Planner`

Purpose: propose the edits needed to make a match usable.

Ports:

- input: accepted match
- input: compatibility evidence
- output: transformation plan

OML relationships:

- `TransformsToFit`
- `SuggestsTransposeFor`
- `SuggestsTimeStretchFor`
- `PlansGainFor`

## First Prototype Scope

Keep the first prototype to these concepts:

- one requesting audio object,
- one candidate audio object,
- one matcher DLL object,
- one analyzer DLL object,
- one planner DLL object,
- one accepted match,
- one OML relationship generated from that match.

Avoid showing a full plugin rack, full asset browser, project timeline, world map, or giant score matrix in the first version.

## Terminology Recommendation

Use these terms:

- **Audio Object**: a song section, stem, loop, or candidate material.
- **DLL Object**: a loadable studio module that processes, analyzes, matches, plans, or provides audio.
- **Match Request**: what the requesting object needs.
- **Candidate**: one possible object that satisfies the request.
- **Accepted Match**: the explicit user-approved relationship.
- **Transformation Plan**: the proposed edits needed to fit the match.
- **OML Relationship**: the visual editable object relationship created after acceptance.

Avoid these terms:

- "date"
- "swipe"
- "like"
- "crush"
- "hot or not"

The interaction may be inspired by matchmaking, but the product language should stay studio-professional.
