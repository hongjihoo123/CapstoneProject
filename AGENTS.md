# Project preferences

- Do not use the singleton pattern in project code. Prefer explicit references, scene-persistent managers, or event channels.
- Do not use `FindFirstObjectByType`; use serialized references or event channels instead.
- Never modify scene files unless the user explicitly asks for scene changes; otherwise, change code only.
