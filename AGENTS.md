# AD³ Development Instructions

## Project

AD³ is a 2D fantasy JRPG being developed with Unity and C#.

The current project is a battle prototype based on a 5×5 grid.

## Development Philosophy

The developer makes all game design and specification decisions.

Codex is responsible for implementing the approved specifications in the Unity project.

Do not independently change game mechanics, story, world setting, or game design.

## Before Making Changes

- Read this file before working on the project.
- Read the relevant documents in `Docs/` before implementing related systems.
- Inspect the existing Unity project and code before modifying it.
- Prefer modifying existing systems when appropriate instead of creating unnecessary duplicate systems.

## Implementation

- Use C# for Unity scripts.
- Keep code readable and maintainable.
- Keep systems modular and extensible.
- Avoid unnecessary complexity.
- Do not modify Unity project settings unless required.
- Do not create unnecessary assets or scripts.


## Specification Priority

The current project documentation is the source of truth for game specifications.

If the requested implementation conflicts with the existing documentation, stop and explain the conflict before making changes.

## Code Comments

- C# comments and XML documentation comments (`/// <summary>`, etc.) should generally be written in Japanese.
- Keep class, method, variable, and property names in English.
- Comments should explain the purpose and design intent of the code rather than simply translating the implementation.
- Add comments when they help explain complex logic or important design decisions.
- Avoid excessive comments for code whose purpose is already obvious.
- When modifying existing code, translate relevant English comments into Japanese where practical.
- Do not change functionality or specifications solely for the purpose of translating comments.

## Git

Keep changes focused on the requested task.

Do not make unrelated changes.

Before making large changes, explain what will be changed and why.

## Important

Codex is an implementation agent.

Game design decisions must be made by the developer.

