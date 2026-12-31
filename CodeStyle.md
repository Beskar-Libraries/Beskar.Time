# C# Code Style & Architecture Guidelines

This document defines the mandatory coding style, performance, security, and architecture guidelines for the `Beskar.Time` repository.

## File & Type Organization
* **Strictly One Type Per File**: Never declare more than one top-level type (`class`, `struct`, `record`, `record struct`, `interface`, `enum`, or `delegate`) in a single `.cs` file. Small models, records, exceptions, converters, and enums must each reside in their own dedicated file.
* **File Naming**: Every `.cs` file must match the name of its declared type. Partial types split by responsibility must use `<TypeName>.<Responsibility>.cs`.
* **File-Scoped Namespaces & Clean `using` Directives**: Always use file-scoped namespaces (for example, `namespace Beskar.Time.Contracts.Models;`). Never inline long namespace prefixes on type names; import namespaces with `using` directives instead.

## Indentation & Spacing
* **3-Space Indentation**: Always use exactly **3 spaces** for indentation across C# files. Never use tabs or 4 spaces.
* **Line Endings**: Use LF (`\n`), UTF-8 without BOM, no trailing whitespace, and a final trailing newline (as enforced by `.editorconfig`).
* **Clean Vertical Spacing & Logical Blocks (No Code Blobs)**: Separate distinct conceptual sections with a single blank line (guards/validation, setup, processing phases, control-flow blocks, cleanup, and returns). Never use consecutive blank lines or leading/trailing blank lines directly inside `{` or `}`.

## Code Clarity & C# Language Features
* **Precise & Self-Explaining**: Type, method, and variable names should clearly state their intent.
* **Sharp XML Comments**: Document public APIs with concise XML summaries. Write single-line `<summary>` comments on one line for members; keep multi-line `<summary>` blocks for top-level types.
* **Implicit Typing (`var`)**: Prefer `var` for local variable declarations whenever the type is clear.
* **Explicit `public` in Interfaces**: Always write an explicit `public` access modifier on every interface member (methods, properties, indexers, events, and `static abstract` members).
* **Extension Blocks (`extension(...)`)**: Always declare extension methods and properties using C# 14 `extension(...)` blocks rather than legacy `this T` extension parameters.
* **Explicit Culture / `IFormatProvider`**: Always pass `CultureInfo.InvariantCulture` (or an explicit `IFormatProvider`) to `Parse`, `TryParse`, `ToString`, and `TryFormat` whenever an overload accepts one.
* **Collection Expressions**: Prefer C# collection expressions (`[1, 2, 3]`, `[]`) over array creation expressions (`new T[] { ... }`, `new[] { ... }`, `Array.Empty<T>()`).
* **No `.Success!` & Avoid Null-Forgiving (`!`)**: Handle `Result<TSuccess, TError>` via `HasValue` / `Failed` and use explicit null guards instead of `!`.
* **Explicit `// ignored` in Empty `catch` Blocks**: Never leave an intentionally empty `catch` block blank in non-test code; always place `// ignored` inside the block.
* **Fail Closed on Time Ambiguity & Parsing**: Validate RFC 9557 offset-to-zone consistency, reject malformed or non-canonical wire inputs, reject conflicting duplicate request timezone headers, and shield observer exceptions.

## Performance & Span-First Design
* **Prefer Span-Based Operations**: Default to `Span<T>`, `ReadOnlySpan<T>`, `Memory<T>`, and `IBufferWriter<T>` for ISO 8601, RFC 3339, RFC 9557, RFC 9110 HTTP dates, and Cron parsing/formatting without intermediate string allocations.
* **Stack & Pooled Memory**: Use `stackalloc` for bounded scratch buffers and `Beskar.Memory` pooled owners (`BufferWriter<T>`, `SpanOwner<T>`) for larger buffers, always disposing deterministically.
* **Zero Reflection & NativeAOT Ready**: Keep library hot paths reflection-free, trim-safe, and allocation-conscious. Avoid LINQ, boxing, and closure captures in hot paths.

## Beskar Ecosystem Usage
* **Use `Beskar.Memory` Primitives**: Prefer `Beskar.Memory` (`Result<TSuccess, TError>`, `VoidResult<TError>`, `BufferWriter<T>`, `SpanOwner<T>`) and `[FastEnum]` from `Beskar.Memory.Code.EnumGenerator` with `PrivateAssets="analyzers;build;buildTransitive"`.
* **Optional First-Party Adapters**: Keep `Beskar.Time.Validation`, `Beskar.Time.EntityFrameworkCore`, `Beskar.Time.AspNetCore`, and `Beskar.Time.Audit` cleanly decoupled under `Adapters/`.

## Testing Guidelines
* **Framework**: Use `TUnit` on `Microsoft.Testing.Platform`.
* **Deterministic Tests**: Keep all tests 100% deterministic via `FakeClock`, `RuleDateTimeZone`, injected `TimeProvider`, and isolated in-memory stores; never use sleeps or wall-clock dependencies.
* **No Underscores in Test Names**: Test method names must use PascalCase with no underscores (`_`).
* **Zero Comments in Tests**: Test files must not contain any inline, block, or XML comments.
