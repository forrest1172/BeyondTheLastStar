# GreenText & TODE — v0.1

**Project:** Beyond the Last Star  
**Status:** Proposed specification, 28 December 2026  
**Audience:** Game designers, Unity developers, and future ship engineers

## 1. Scope and design commitments

GreenText is a line-oriented, imperative domain-specific language for programmable machinery aboard simulated spaceships. TODE (Totally Original Development Environment) is the in-game editor, compiler, debugging interface and process manager. Source files use the extension `.gt`.

The language must read like a greentext story, remain approachable to non-programmers, reward automation experience, and provide repeatable behavior. It must not be necessary to program a ship to operate it manually. Machine controllers, not scripts, own physical state and enforce interlocks. The server/host owns execution in multiplayer.

Sections 2–12 define the **proposed v0.1 contract**. Sections 13–15 define the first working TODE release. Section 16 proposes later features; those are not valid v0.1 syntax. All limits and rates are initial tuning defaults, not established performance measurements. The design is independent of any existing Unity repository; no project files have been changed.

## 2. Source files and lexical rules

- UTF-8 text; normalize CRLF to LF on import; an optional UTF-8 BOM is ignored. Final newline is optional.
- Every authored source line begins at column 1 with the literal marker `>`. An empty marked line `>` is valid. A trailing empty record produced by a final newline is not itself a source line. Unmarked blank lines are errors.
- After the marker, indentation is allowed but does not determine structure. Use two spaces per indentation level. TODE adds the marker automatically when the player inserts a line; imported files are validated rather than silently rewritten.
- One statement per marked line. No semicolons, braces, or multiline expressions. Blocks close explicitly. No colon after a block header.
- A comment starts with `#` outside a string and extends to the end of the line. `># comment`, `>  # comment` and inline comments are valid.
- Keywords, identifiers, device names and command literals are case-sensitive in v0.1. The canonical style is lowercase snake_case. Identifiers match `[A-Za-z_][A-Za-z0-9_]*`; case still matters. Identifier length maximum: 48 ASCII characters. Dotted names are registered sensor paths, not general property access.
- Reserved v0.1 keywords: `be set if unless else nah while forever wait say cooked end stop bail break again continue true false and or not`. Future-reserved words: `imagine do give mfw tfw remember forget try cope yeet sus bet meanwhile until require scan hold regulate screen show button`. A future-reserved keyword produces an unsupported-feature diagnostic rather than being silently interpreted as a command. No reserved word can be a declared identifier or a command's leading word.
- Spaces and tabs between tokens are equivalent. The editor uses spaces. Quoted strings may contain spaces and Unicode. Recognized escapes: `\\`, `\"`, `\n`, `\t`. Invalid escape sequences or unterminated strings are errors.
- Number literals are unsigned decimals such as `0`, `12`, `0.25`; negative values use unary minus. Decimal separator is always a period. Scientific notation is not part of v0.1. A numeric literal needs digits both sides of a decimal point when it has one.
- Tokens use longest-match operators, so `>=`, `<=`, `==`, `!=` are each one token. The source marker is removed before tokenization; a later `>` is the usual greater-than operator.
- Each token and instruction retains a one-based source line and column for diagnostics.

Example:

```text
># manually count light flashes
>be flashes 3
>while flashes > 0
>  lights off
>  wait 1
>  lights on
>  wait 1
>  set flashes flashes - 1
>cooked
>say "act normal"
```

## 3. Values, variables and sensors

| Type | Examples | Meaning |
|---|---|---|
| Number | 42, -3, 0.5 | Finite binary64 floating-point scalar |
| Boolean | true, false | Strict logical value |
| String | "act normal", "" | Text |

No null, arrays, objects, implicit truthiness, or implicit number/string conversions. Integer-like numbers are represented by Number; do not promise arbitrary-precision arithmetic. Decimal values use ordinary floating-point semantics (0.1 + 0.2 need not equal 0.3 exactly). IEEE non-finite results (NaN, infinity) fault; division or remainder by zero faults.

**Declarations.** `be name expression` evaluates the initializer once and creates a variable of that type. `set name expression` assigns an existing variable of the same type. A variable must be declared before use; no implicit creation. Scope is lexical: program root, each conditional branch, and each loop body have their own scopes. A loop body gets fresh locals on every iteration. Nested blocks can access and update outer locals. Duplicate names in an active enclosing scope, redeclarations in the same scope, and collisions with globally registered sensor aliases are compile errors. Separate sibling scopes may use the same name. A declaration's initializer cannot read that variable before declaration.

**Lifetime.** Variables exist only in the running process. Each new run starts fresh. No persistence or access to another process's locals in v0.1.

**Sensors.** A read such as `reactor.temp` resolves a typed entry in the station's immutable API manifest at compile time and reads an authorized simulation snapshot during execution. Bare sensor aliases, such as `ore` and `storage_full`, are optional manifest entries mapping to canonical paths, not variables. Read-only sensors cannot be targets of `be` or `set`. A disconnected, unauthorized, unpowered or invalid sensor read faults. Do not substitute zero or false for an unavailable sensor.

**Types.** The compiler knows the type of each expression from literals, declarations and manifested sensor types. It rejects incompatible assignments, expressions, conditions and command arguments; runtime checks still reject invalid data received from a device.

## 4. Operators and expressions

Ordered from highest to lowest precedence:

| Operators | Semantics |
|---|---|
| parentheses | Explicit grouping |
| unary -; not | Numeric negation; Boolean negation |
| * / % | Multiplication, division, remainder (sign follows dividend) |
| + - | Number addition/subtraction; String + String concatenation only |
| < <= > >= | Numeric comparisons |
| == != | Equality and inequality, operands must have same type |
| and | Short-circuit Boolean AND |
| or | Short-circuit Boolean OR |

Binary operators at each level associate left to right. Relational and equality chains at the same level are not permitted (write `a < b and b < c`). `not` has unary precedence: use `not (a > 5)`, not `not a > 5`. String equality uses ordinal, case-sensitive comparison. Operands evaluate left to right except for short-circuiting. No side effects are allowed in expressions; machine actions are statements, not expressions.

Conditions must be Boolean. Time is expressed in simulation seconds. Device quantities have units defined by the station API (e.g. temperature in °C, charge as a percent from 0 to 100); the language does not do automatic unit conversion.

## 5. Statements and blocks

| Form | Semantics |
|---|---|
| `be name expression` | Declare typed local |
| `set name expression` | Change an existing local |
| `say expression` | Log a Number, Boolean or String |
| `wait expression` | Yield until the requested simulation seconds elapse |
| `if condition` | Execute body if true |
| `unless condition` | Execute body if false |
| `else` / `nah` | Optional alternate branch of the innermost open if/unless |
| `while condition` | Evaluate condition before each iteration |
| `forever` | Loop indefinitely unless stopped, broken or faulted |
| `bail` / `break` | Leave the nearest enclosing loop |
| `again` / `continue` | Jump to next iteration of nearest enclosing loop |
| `cooked` / `end` | Close the innermost block; either spelling is valid |
| `stop` | Successfully terminate the entire process |
| registered command | Request an action and await completion or fault |

`else` and `nah` are exact aliases. There is no `else if` shorthand; nest another condition in the alternate branch. A branch may be empty. A loop can be empty but will be subject to runaway limits. A closing keyword cannot carry arguments; it always closes the innermost block, never a named block. Closing the root, duplicate alternate branches, a stray alternate branch, an unclosed block, or a loop-control statement outside a loop is a compile error. Reaching the end of the program is equivalent to `stop`.

`say` formats numeric values invariantly, uses `true`/`false` for booleans and logs strings as text. It is not string interpolation. A log line records process ID, sim timestamp and source line. Logs have no markup execution.

`wait` requires a finite, nonnegative Number no greater than 86,400 seconds. `wait 0` yields until at least the next scheduler tick. A wait completes on the first eligible tick at or after its deadline. It never busy-waits.

Example:

```text
>be remaining 3
>while remaining > 0
>  if remaining == 1
>    say "last one"
>  nah
>    say remaining
>  cooked
>  set remaining remaining - 1
>  wait 0.5
>cooked
>say "we are so back"
```

## 6. Formal grammar (v0.1)

EBNF describes the lines after the leading marker, comment removal and horizontal whitespace handling. NL represents the original logical line boundary; a final LF is synthesized for parsing only. Literal terminal words in quotes are exact tokens. Parentheses in quoted terminals are actual source characters.

```ebnf
program       = { statement | NL } , EOF ;
statement     = simple , NL
              | conditional | loop ;
simple        = "be" , IDENT , expr
              | "set" , IDENT , expr
              | "say" , expr
              | "wait" , expr
              | "stop"
              | ("bail" | "break")
              | ("again" | "continue")
              | command ;
conditional   = ("if" | "unless") , expr , NL ,
                body ,
                [ ("else" | "nah") , NL , body ] ,
                close , NL ;
loop          = ("while" , expr | "forever") , NL ,
                body , close , NL ;
body          = { statement | NL } ;
close         = "cooked" | "end" ;
expr          = or_expr ;
or_expr       = and_expr , { "or" , and_expr } ;
and_expr      = equality , { "and" , equality } ;
equality      = comparison , [ ("==" | "!=") , comparison ] ;
comparison    = sum , [ ("<" | "<=" | ">" | ">=") , sum ] ;
sum           = product , { ("+" | "-") , product } ;
product       = unary , { ("*" | "/" | "%") , unary } ;
unary         = ("-" | "not") , unary | primary ;
primary       = NUMBER | STRING | "true" | "false"
              | IDENT | sensor_path | "(" , expr , ")" ;
sensor_path   = IDENT , "." , IDENT , { "." , IDENT } ;
command       = COMMAND_SIGNATURE_MATCH ;
```

The parser terminates a body at its allowed block-boundary token or EOF and diagnoses other boundary tokens; the grammar is not a license to treat boundary keywords as commands. Command signature matching is defined in section 7. Syntax, scope, name resolution, type checks and command binding are all required before program execution.

## 7. Machine interface and command resolution

Language statements are distinct from commands. A station's API manifest lists its available sensor names and command signatures. The lexer tokenizes command lines normally; the compiler matches a non-keyword line against exactly one registered command signature. No arbitrary C# function calls, object traversal or reflection.

Each command signature consists of literal tokens, enum positions with explicitly permitted bare words, and typed expression positions. Non-final expression positions must be parenthesized; a final expression position consumes all remaining tokens. Unknown, ambiguous or trailing unexpected tokens are compile errors; manifests with overlapping signatures are rejected during registration. An enum word is interpreted as a literal in its signature, not read from a variable. Argument expressions are evaluated once at issue time.

Examples:

| Signature | Valid call | Notes |
|---|---|---|
| lights on | lights on | Fixed literal operation |
| lights off | lights off | Fixed literal operation |
| `reactor throttle <Number>` | `reactor throttle 50 + boost` | Final argument expression |
| `lights <zone:enum> <mode:enum>` | `lights cargo red` | Enumerations from manifest |
| `transfer <Number> to <target:enum>` | `transfer (amount + 1) to storage` | Parenthesized non-final expression |
| process ore | process ore | Fixed words; ore in an expression can separately be a sensor alias |
| store output | store output | Fixed words |

The first two are the only mandatory actuator commands for v0.1. Other signatures demonstrate the extensible design and are not required to exist. The v0.1 demonstration manifest also contains typed read-only sensor `lights.on: Boolean` and optional demo sensor aliases. Device identifiers map to stable IDs on the ship rather than scene names.

**Command execution contract:** The authoritative runtime checks the process's station capability and initiating principal's current permissions on every request. The command registry resolves the registered device, validates arguments, power, availability, and current state, and submits the action through its existing machine controller. The machine may complete immediately, be in progress, or fail with a reason. The VM always yields after issuing a command, even when it completes immediately, and resumes at the next eligible scheduler visit only after success. Every action handle has a bounded simulation-time deadline (default 30 seconds; a manifest may specify up to 600 seconds). Failed, denied, disappeared, canceled or timed-out actions fault the process. A timed-out or canceled script asks the controller to cancel the outstanding request where supported; it does not assume a partially completed action is reversible. No automatic retry in v0.1.

Commands are acknowledged, not fire-and-forget. A failed command must never silently continue execution. `lights on` and `lights off` are idempotent and confirm the controller's current logical state, which is not necessarily a guarantee of physical illumination when a bulb fails. The controller defines the difference explicitly.

Sensors read from the current simulation tick's immutable snapshot. Ship changes from commands issued this tick are observed in a subsequent snapshot; a read never aliases mutable Unity state. Devices enforce their own interlocks independently of scripts and physical controls. A registry is a capability allowlist, not a way around the machine controller.

### Later mining example (requires mining API)

```text
>while ore > 0
>  if storage_full
>    say "nowhere to put this"
>    stop
>  end
>  process ore
>  store output
>cooked
```

In this proposed manifest, ore is a Number alias (remaining raw feed units), storage_full is a Boolean alias, and process ore / store output are fixed commands. Each processes or stores a defined batch. The controller atomically checks its inventory and capacity at the time of the action, since storage can fill between sensor read and command issue. Missing capacity or ore is a reported action failure, not item duplication. This is valid language syntax once those commands and sensors are registered; the mining simulation is not a v0.1 deliverable.

## 8. Interpreter and execution model

Use a C# core library with no UnityEngine dependency. Pipeline:

1. Normalize source and scan marked lines.
2. Lex tokens with source spans.
3. Parse a typed AST, using recursive descent for expressions and a block stack or recursive parser for statements.
4. Resolve lexical names and validate types, loop control, sensor paths, and command signatures against the station manifest.
5. Compile to immutable instruction records and expression trees (or bounded expression bytecode). Resolve jumps to instruction indices. Keep source map.
6. Execute a copy-independent VM process from the compiled program. No dynamic C# evaluation, reflection or general-purpose OS access.

Recommended instructions: ENTER_SCOPE, LEAVE_SCOPE, DECLARE, ASSIGN, PRINT, WAIT, COMMAND, JUMP, JUMP_IF_FALSE, HALT. The compiler emits scope-unwinding instructions before break/continue jumps. A loop continues at its condition or its body-entry point for forever. Every scope exit clears that scope's local slots. Logical operators short-circuit within expression evaluation.

A process maintains PID, station and ship IDs, initiating principal, source file revision and hash, API manifest version, instruction pointer, typed locals/slots, scope stack, execution status, optional wake deadline, optional action handle and diagnostic/log references.

States: Ready -> Running -> WaitingTime / WaitingDevice / Ready / Completed / Faulted. Killed is an explicit terminal state available from any nonterminal state. Ready includes budget-yielded processes. A running process executes only within one scheduler visit; after yielding it is not revisited until the next simulation tick. Completed includes explicit stop and natural end. There is no interactive pause/resume or debugger step requirement in v0.1.

### PLC-style scheduled execution

Default automation tick: 20 Hz on the authoritative simulation clock (50 ms). Schedule order per tick: advance machine simulation and poll completion; capture sensor snapshot; visit runnable processes fairly (round robin); submit validated actions in deterministic scheduler order. An action result is consumed on a later eligible visit. A controller arbitrates competing requests; for the lighting demo, last accepted action in scheduler order wins. Scripts share machine state, not variables.

This is **PLC-inspired**, not an IEC 61131-3 implementation. Programs are persistent cooperative tasks; they do not automatically re-run every scan. The scan model provides predictable sensor inputs and bounded execution. A future scan construct can introduce cyclic program entry semantics.

Use double simulation time for wait deadlines. Pausing the simulation pauses waits. A server stall must not advance time independently from the world simulation. On a regular 20 Hz clock a delay can be rounded up by up to a tick under normal uncongested conditions; scheduling congestion, device latency and pauses can add delay.

### Proposed bounds

| Resource | Initial v0.1 default |
|---|---:|
| Source file size | 16 KiB UTF-8 |
| Source lines | 512 |
| Saved files per station | 32 |
| Block depth | 16 |
| Expression depth | 32 |
| Tokens per expression | 128 |
| Variable slots per process | 128 |
| String length | 512 UTF-16 code units |
| Instruction count per compiled program | 4,096 |
| Active processes per computer | 4 |
| Active processes per ship | 16 |
| Active processes per server | 64 |
| Cost budget per process visit | 100 units |
| Global automation budget per tick | 2,000 cost units |
| Consecutive budget-only yields before fault | 100 |
| Logs per process per simulation second | 10; excess summarized |
| Station log retained | 256 entries, including fault/kill records |

Each opcode costs at least one unit; charge expression node evaluation too. V0.1 may evaluate an expression atomically after pre-charging its bounded cost; a single instruction whose worst-case cost exceeds the per-visit budget must be rejected at compilation or lowered into smaller resumable instructions. Registry lookups must be bounded, and command handlers must not perform blocking or unbounded work. Enforce string size at concatenation/formatting, not only source input. If there is insufficient global budget for a process's next instruction, rotate it fairly to a future tick; waiting for global scheduling does not count as a runaway yield.

One budget-only yield can be entirely legitimate. After 100 consecutive visits that exhaust a per-process slice without hitting a wait, command or completion, fault with GT-RUNAWAY. Explicit wait (including wait 0) or action yield resets that counter. Bounds are configurable server policy; aggregate scene profiling is required before raising any limit.

## 9. Faults, diagnostics and logs

Compilation is all-or-nothing: no process starts with errors. Runtime faults stop the process, free its active slot, log the failure and retain a bounded diagnostic history. Never roll back previously completed physical actions automatically. A runtime fault in one process does not fault other processes or Unity.

Every diagnostic has stable code, severity, source file/revision, source line/column (or source-independent context), human-readable message, and optional humorous headline. Compiler and runtime categories remain distinguishable.

| Code | Headline | Technical explanation |
|---|---|---|
| GT001 | lost the greentext | Line must begin with > |
| GT002 | words cannot describe | Invalid token or unterminated string |
| GT003 | uncooked block | Missing or unexpected block terminator |
| GT004 | what is bro talking about | Unknown identifier or sensor |
| GT005 | that ain't it | Incorrect operand/assignment/argument type |
| GT006 | already be'd | Duplicate/conflicting declaration |
| GT007 | bro went nowhere | Loop control outside a loop |
| GT008 | command not found | Unknown or ambiguous device signature |
| GT009 | not in this build | Reserved future feature |
| GT010 | too much lore | Source, nesting, expression or program limit |
| GT-DIV0 | math ain't mathing | Division/remainder by zero |
| GT-NUMERIC | math ain't mathing | Non-finite arithmetic or invalid numeric sensor |
| GT-WAIT | time is a construct | Wait duration outside supported range |
| GT-DENIED | who do you think you are | Permission denied |
| GT-OFFLINE | bro is not responding | Device or sensor unavailable |
| GT-DEVICE | it is what it is | Device rejected/failed; include machine reason |
| GT-TIMEOUT | still waiting | Action exceeded its deadline |
| GT-RUNAWAY | bro is still yapping | Repeated budget-only yields |
| GT-MEMORY | brain full | Runtime storage or process limit exceeded |

Errors must identify the failing source line. Example:

```text
bad_vibes.gt:4:3 [GT-OFFLINE] bro is not responding
Lighting controller is unpowered.
Process 12 faulted; previous completed commands remain applied.
```

## 10. Ship lifecycle, authority, and boundaries

- A process belongs to a station/ship computer, not a player avatar. Walking away, closing TODE or disconnecting the initiating client does not stop it.
- Programs execute with the intersection of computer capabilities and the initiating principal's current permissions. Permission revocation blocks future access even if the source was compiled earlier. Do not grant broad authority on reconnect. An authorized operator can kill another process on that station according to station policy.
- Power loss or destruction of a computer kills its processes and requests cancellation of outstanding actions where possible. It does not reset completed machine state. Files survive ordinary power cycling in the save model; physical storage destruction behavior can be expanded later.
- Saving copies source and metadata into the authoritative game save. V0.1 saves files, not live execution state, deadlines or variables. Reloading does not auto-run scripts. Manual run starts a fresh process.
- Editing and saving while a process runs creates a new file revision. Active processes keep an immutable old compiled revision; logs show the revision. No hot reload in v0.1.
- No arbitrary real file paths, OS processes, network sockets, credentials, Unity object references, arbitrary methods, unbounded dynamic allocation, dynamic evaluation, or user access to engine logs. File names are validated virtual basenames: 1–48 ASCII letters/digits/underscore/hyphen before .gt. Case-insensitive uniqueness and canonical lowercase storage; no path separators or traversal.
- The host/server validates source, request sizes, permissions, station access and process ownership. It recompiles untrusted source; never accept client-provided instruction lists as authoritative. Apply control request rate limits and bound log/UI replication. Remote Unity integration is an adapter, not part of the language core.

## 11. Reference programs and expected behavior

### bad_vibes.gt (mandatory end-to-end demo)

```text
>be pause 1
>be flashes 3
>while flashes > 0
>  lights off
>  wait pause
>  lights on
>  wait pause
>  set flashes flashes - 1
>cooked
>say "act normal"
```

Starting with deck lights on, the successful command sequence is off, on, off, on, off, on. Each one-second wait is measured after the relevant command acknowledgement. Six waits occur, so total elapsed simulation time is at least six seconds, with additional tick/command overhead. Final lights state is on, one act normal message appears, and the process completes. If a command fails before the end, the message must not appear.

### poll_lights.gt (sensor demo)

```text
>forever
>  if lights.on
>    say "lights are on"
>  nah
>    say "lights are off"
>  cooked
>  wait 1
>cooked
```

Manually changing the lights updates the next relevant snapshot. The process remains active until killed or faulted. It does not control the lights.

### dont_yap.gt (runtime limit demo)

```text
>forever
>  be n 1
>cooked
```

The loop has a fresh lexical local on each iteration. It must yield to the game and ultimately fault with GT-RUNAWAY on exceeding the configured consecutive budget-only limit. Unity must remain responsive.

## 12. Version policy

Embed language version and API manifest version in the compiled program and file metadata. A plain .gt source without metadata imports as the explicitly selected version (v0.1 initially). Unsupported versions must diagnose rather than silently reinterpret the file. Aliases accepted in a released version should not change meaning. Future statements are reserved as above, but syntax and semantics remain subject to later design approval.

## 13. TODE v0.1 functional requirements

TODE is opened at a ship station CLI via `tode` (file picker or most recent file) or `tode bad_vibes.gt` (open or create the named file). Its first working Unity version must include:

| Function | Minimum behavior |
|---|---|
| File editor | Monospace source, caret/selection, multiline editing, insertion of > on newline, indentation assistance, paste/import validation |
| File persistence | New, open, save, save-as; dirty indicator and confirmation before discarding changes; revisioned virtual station files |
| Language feedback | Check command, file/line/column diagnostics, explicit compile errors; syntax highlighting for known keywords, strings, numbers, comments and devices is preferred, not a release blocker |
| Execution | Run currently saved revision (save dirty source on explicit Save & Run); never execute stale source silently; process ID, state and revision shown |
| Process control | List running scripts, stop/kill selected process; no debugger or step-through requirement |
| Console | Per-station bounded log with process ID, time, severity, source location; runaway/fault information and scrolling |
| Discovery | Show available command signatures and sensor names/types, units, permission/availability state; help lights, help wait |
| Physical interaction | Working physical light switch and actual deck Light objects both use one light controller, so manual and scripted changes reflect the same state |
| Station lifecycle | Reopen editor while a process is running; kill scripts when station loses power; persist saved files on reload |
| Authority seam | Runtime is separate from UI/input; commands use an authority service. First vertical slice runs in local authoritative mode, not a claim of verified multiplayer support. |

Suggested terminal commands: `tode [filename]`, `ls`, `run filename`, `jobs`, `kill pid`, `devices`, `help [topic]`. These are CLI commands, not GreenText source. `run` loads a saved revision only; `kill` cancels a process; `stop` inside a script terminates itself successfully.

### Suggested editor layout

```text
┌ TODE / ENGINEERING_01 / bad_vibes.gt* ──────────┐
│ Files        │ Editor                   │ State │
│ bad_vibes.gt │ 1 >be pause 1            │ PID 12│
│ poll_lights  │ 2 >be flashes 3          │ WAIT  │
│              │ 3 >while flashes > 0    │ v0003 │
│              │ 4 >  lights off         │       │
├──────────────┴──────────────────────────┴───────┤
│ New | Save | Check | Save & Run | Stop | Devices │
├────────────────── STATION LOG ──────────────────┤
│ [12] waiting 1.0 s                               │
│ [12] lights acknowledged off                     │
└─────────────────────────────────────────────────┘
```

Inputs should be captured while the terminal has focus (no accidental movement or weapon inputs). For an initial test scene, build a screen-space UI with whichever UI stack the project already uses. If no preference exists, Unity Canvas and TextMeshPro input are a pragmatic initial choice. A custom code editor, line highlighting and in-world render texture can come after the execution loop works. The project has not been inspected, so UI stack and integration paths are recommendations, not verified existing settings.

## 14. Unity architecture and backlog

Keep core code in its own assembly definition with no Unity references; adapters depend inward on Core. Suggested modules and responsibilities:

```text
Assets/_Project/GreenText/
  Core/
    Language/SourceText, Token, Lexer, Parser, AST
    Compilation/TypeChecker, Binder, Compiler, Instruction, SourceMap
    Runtime/Value, VirtualMachine, Process, Scheduler, Limits
    Contracts/ISensorSnapshot, ICommandRegistry, IActionHandle
  ShipIntegration/
    ShipAutomationHost, StationContext, PermissionPolicy
    ShipDeviceRegistry, SensorSnapshotBuilder, LightDeviceAdapter
    StationFileStore, SaveGameAdapter
  TODE/
    TerminalRouter, TodePresenter, TodeEditorView
    ProcessListView, DeviceBrowserView, StationLogView
  Tests/
    EditMode/LanguageTests, CompilerTests, VMTests
    PlayMode/TodeLightIntegrationTests
  Demo/
    AutomationTestScene
    bad_vibes.gt, poll_lights.gt, dont_yap.gt
```

Names and asset paths are illustrative; reuse the game's existing conventions when the repository is inspected. The core can be tested against fake clocks and devices without entering Play mode. Recommended command execution abstraction (pseudocode rather than final checked-in C#):

```csharp
interface IShipCommandRegistry
{
    // Compiler resolves signatures against the station manifest.
    CommandBinding Bind(CommandSyntax syntax, ApiManifest manifest);

    // Runtime validates authority and issues a bounded action.
    IActionHandle Issue(CommandBinding command, Value[] args,
                        ProcessAuthority authority);
}

interface IActionHandle
{
    ActionState State { get; }  // Pending, Succeeded, Failed, Canceled
    string FailureReason { get; }
    void RequestCancel();
}
```

The device registry provides descriptors, not callable arbitrary methods. A fake lighting controller is enough to prove the protocol in core tests. In Unity, wire one lighting controller to an actual Light component or a deck light group and a physical button. Its adapter updates the shared control state; the read sensor comes from that state.

### Build order / release gates

| Milestone | Work | Exit criteria |
|---|---|---|
| M0 — Harness | Create isolated test scene, core assembly/tests, fake clock/device, real deck lighting controller, physical toggle | Manual light toggle works and authoritative adapter can read it |
| M1 — Language | Marker handling, lexer, parser, AST, expression precedence, scope and type checks, diagnostics | Reference programs parse; malformed tests produce stable errors without execution |
| M2 — VM | Compile instruction stream, scope closure, jumps, scheduler, waits, command handles, limits, bounded logs | Fake-clock tests reproduce expected light sequence and fail correctly |
| M3 — Ship binding | Registry manifest, sensor snapshot, real light adapter, command failure/power policy | Core program changes actual lights; manual and script share state; offline faults |
| M4 — TODE | Station CLI, source editing and marker insertion, save/list/open/revisions, check/run/kill, logs and device help | All mandatory TODE actions work in test scene; close/reopen while running |
| M5 — Hardening | Persistence, source limits, process limits, runaway, two concurrent scripts, access and lifecycle tests | Acceptance suite below passes; no freezing, stale execution or command bypass |
| M6 — Multiplayer integration (next gate) | Authoritative server simulation, RPC/message adapter, server-controlled filesystem, request checks, process/log replication, disconnect/ownership tests | Two connected players observe the same device state and process state; unauthorized commands rejected. No release to public multiplayer until validated. |

M0–M5 are the first working local-authoritative TODE v0.1. If the target is a multiplayer release, M6 is mandatory before that release, even though it is not required to demonstrate the VM. Do not implement mining, reactor, networking infrastructure, custom HMI screens or PID tuning just to prove the language.

## 15. Acceptance tests

Automated EditMode tests should cover source/token handling, parser and binder, expression operators, fake clock/device and scheduler. PlayMode tests cover Unity lights, the station, UI orchestration, game persistence and lifecycle. The test suite is a release plan, not a claim that tests have been created or passed.

| ID | Scenario | Expected result |
|---|---|---|
| L01 | Missing > on blank or normal line | GT001; no program starts |
| L02 | >while flashes > 0; inline #; quoted # and escaped quote | Marker, operator, comment, string remain distinct |
| L03 | 2 + 3 * 4; (2 + 3) * 4 | 14 and 20 |
| L04 | false and unavailable_boolean_sensor with valid sensor name | false without reading the unavailable sensor |
| L05 | Two nested blocks and both end/cooked | Correct matching and control flow |
| L06 | Stray nah, duplicate else, missing close, break outside loop | Compile-time diagnostic |
| L07 | set before be; shadow active outer variable; variable outside scope | Compile-time diagnostic |
| L08 | be inside loop; update outer variable; bail and again | Fresh locals, correct outer value, correct loop jumps and scope cleanup |
| L09 | set boolean to number; if number; invalid command argument | Compile-time type error |
| L10 | Unknown command, sensor, ambiguous registered signature, future keyword | Compile or registration error; no command executes |
| R01 | bad_vibes.gt with fake clock and initial lights on | Exactly three off/on cycles, six waits, one final log, Completed |
| R02 | Wait zero, fractional duration, pause simulation | No same-visit resume; proper deadline and pause behavior |
| R03 | Division by zero, non-finite result, negative or excessive wait | Runtime fault or equivalent compile-time rejection before execution |
| R04 | Pending machine action, then success; separate rejected action | No next instruction before success; rejection faults and leaves prior effects |
| R05 | Pending action exceeds deadline; action timeout cancellation unsupported | Fault; cancellation requested; no false claim of rollback |
| R06 | Kill during wait and while device pending | No further instructions; best-effort cancellation; slot released |
| R07 | Tight infinite loop; second runnable process | Bounded ticks, second process advances, runaway faults |
| R08 | Process/log/string/source limits and full global budget | Limits enforced; other processes and UI remain responsive |
| R09 | Sensor changes between ticks; API offline/permission revoke | New snapshot seen next visit; unavailable/denied access faults |
| R10 | Two scripts issue opposite light actions same tick | Documented deterministic controller arbitration |
| U01 | Open TODE via station, enter script, save, check, run | Saved revision starts and visible logs show PID/state |
| U02 | bad_vibes.gt against real scene lights | Same sequence and final on state; physical switch sees it |
| U03 | Shut controller or station down mid-script | Controller fault or station kill as appropriate; no final success log |
| U04 | Close editor and reopen, then kill | Process continued off-screen; authorized kill stops it |
| U05 | Save new revision while old program runs | Existing process retains old revision; new run uses new source |
| U06 | Save game, reload, open file | File survives, no unexpected process restarts |
| U07 | Attempt traversal or oversized source | Rejected by authoritative file store |
| N01 | Two clients (M6) run/observe station and lights | One server-side execution, replicated results |
| N02 | Unauthorized client tries command, device read, file edit or kill (M6) | Server denies; no physical side effects |
| N03 | Initiator disconnects while process runs (M6) | Process continues under still-valid authority, logs visible to authorized operator |

## 16. Language evolution — proposed extensions, not v0.1

These keywords retain the greentext tone, but should be added only after the v0.1 architecture is solid. Each extension needs its own grammar, limits, authority and lifecycle tests before becoming normative.

| Target | Keyword | Proposed behavior |
|---|---|---|
| v0.2 | until condition | Yield at least once if false, then poll snapshots until Boolean true; wait timeout policy TBD |
| v0.2 | require condition | Assert a Boolean precondition, fault with an interlock explanation if false |
| v0.2 | bet count | Fixed-count loop; evaluate count once, require nonnegative whole Number within limit |
| v0.2 | imagine name params / do / give | Define typed functions, invoke, return; bounded call depth; calling syntax and type declarations TBD |
| v0.2 | try / cope | Catch defined runtime device/action faults; no catch of kill, revoked authority or runaway |
| v0.2 | yeet / sus | Raise user fault / assert a condition; finalize whether sus aliases require |
| v0.3 | remember / forget | Typed persistent station storage keyed by script identity and name, permission and quota controlled |
| v0.3 | mfw event | Register a discrete machine event handler; bounded queue, no reentrant duplicate handler execution by default |
| v0.3 | tfw condition | Rising edge of a typed Boolean condition, evaluated on a scan snapshot; false-to-true, not every true tick; initially true behavior specified later |
| v0.3 | scan / hold | PLC-style cyclic entry and on-delay timer (nonblocking); scan and timer reset semantics must be defined |
| v0.3 | meanwhile file.gt | Launch authorized child process under existing process caps, with explicit child lifecycle rules |
| v0.4 | regulate | Instantiate a bounded PID-style control function block with units, rate, output clamp, anti-windup, reset, and ownership defined |
| v0.4 | screen / show / button | Declarative HMI definitions with typed data bindings and validated button actions, separate from core VM statements |

Illustrative event script:

```text
>mfw reactor.overheat
>  reactor scram
>  coolant pump max
>  say "unexpected maintenance"
>cooked
```

Illustrative PLC-inspired interlock:

```text
>require airlock.inner.closed
>require airlock.pressure == 0
>airlock.outer open
```

These examples are game-only simulations. A script-level require supplements but cannot override the device's own safety logic. GreenText is educational entertainment, not a certified industrial controller language.

Illustrative programmable HMI:

```text
>screen "Reactor Control"
>  show reactor.temp as gauge
>  show reactor.output as bar
>  button "Emergency Shutdown"
>    reactor scram
>  cooked
>cooked
```

Compile HMI declarations into a validated widget/data binding model in a later feature, not arbitrary Unity UI code. Button actions execute under server permission checks and machine interlocks.

## 17. Definition of done and design decisions to review

The vertical slice is complete when a player can approach a station in a test room, type tode, write and save bad_vibes.gt, press Save & Run, watch real deck lights toggle three times, see act normal in the station log, and verify Completed. They can write their own variation without new C# code, reopen the editor while it runs, stop a runaway process, and diagnose an unpowered controller. Files persist across a save/reload; programs do not automatically restart.

Decisions proposed here without explicit user confirmation: fixed v0.1 keyword list and aliases; case-sensitive identifiers; explicit lexical scope; typed values without coercion; signed values via unary minus; simulation snapshot timing; 20 Hz default scheduling and initial quotas; fail-stop command behavior; source-file persistence but not live VM persistence; local-authoritative-first development; deferral of functions, events, PLC timers, persistent variables and HMI scripting. These can be reviewed before implementing the compiler. No Unity implementation or performance certification is included in this specification.
