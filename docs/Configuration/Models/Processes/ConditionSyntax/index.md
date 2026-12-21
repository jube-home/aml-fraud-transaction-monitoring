---
layout: default
title: Condition Syntax
nav_order: 4
parent: Processes
grand_parent: Models
---

# Condition Syntax

Conditions on the arrows of a process are written in Jube's own small language, in words. It is not the expression
language of the engine, and not the one BPMN tools usually export. This page says what can be written and why it
differs.

## Why it is different

Engines of the Camunda family evaluate expressions written between a dollar sign and curly brackets. Such an
expression can call methods, reach Java classes and reach the engine's own services, and the same characters are what a
template injection attack looks like. Jube therefore does not accept them from anyone: a diagram holds no expression at
all.

Instead the server reads each condition with a parser, refuses anything the language below cannot say, and then writes
the engine expression itself, fully bracketed, into the copy of the diagram it sends to the engine. That copy is never
returned or stored. The words have no property access, method call, index, function, arithmetic or assignment, so
there is no text that means "call something". Words rather than symbols also mean that a condition needs no escaping
inside XML and looks like nothing an attack looks like.

## Conditions

```
not empty review_outcome and review_outcome eq 'reject'
priority ge 4 or (status eq 1 and not blocked)
```

| What                                            | How it is written                                                               |
|-------------------------------------------------|---------------------------------------------------------------------------------|
| Join                                            | `and`, `or`                                                                     |
| Negate                                          | `not`                                                                           |
| Has no value, or is empty text or an empty list | `empty name`                                                                    |
| Compare                                         | `eq`, `ne`, `lt`, `le`, `gt`, `ge`                                              |
| Group                                           | `(` and `)`, up to 8 deep                                                       |
| Variable                                        | Letters, digits and underscores, not starting with a digit, up to 64 characters |
| Text                                            | Between single quotation marks, up to 200 characters                            |
| Number                                          | `4`, `-2.5`                                                                     |
| Other values                                    | `true`, `false`, `null`                                                         |

- Words are lower case and separated by single spaces or brackets.
- Text may hold letters, digits, spaces and `_ . : / @ + , -` only.
- A condition is at most 500 characters and 60 words and symbols.
- A condition must come out as true or false. A text, number or `null` on its own is refused.
- Symbols such as `==`, `&&`, `!` and `+` are not part of the language.

## Binding a variable to a parameter

A step input or output that takes a variable names it, and holds no text:

```
<camunda:inputParameter name="caseId" jube:variable="caseId"/>
<camunda:outputParameter name="note" jube:variable="addNote_result"/>
```

The `jube` prefix is the namespace `http://jube.io/schema/process/1.0`. A parameter without `jube:variable` holds
literal text. A token `[@name@]` in that text is Jube's own and is filled in by Jube, never by the engine.

## Declared variables

A condition or binding may only name a variable the process is known to have:

- the variables the platform sets, such as `caseId`, `caseKeyValue`, `status`, `priority` and those of the events and
  decision requests that start a process;
- the results of the steps, such as `review_outcome`, `ask_result_urgency` or the result variable of a decision task;
- output parameters, form variables, start form variables and call activity targets;
- the names listed on the process itself under **Variables set from outside**, stored as the process property
  `jube.variables` and separated by `|`. List here whatever a trigger, a hook, a called process or the start call sets.

An undeclared name refuses the document. Names that would reach the engine, such as `execution` or `task`, and names
beginning with `jube`, cannot be declared.

## Template markers

No name, note, comment, attribute or text of a definition may hold `${`, `#{`, {% raw %}`{{`{% endraw %}, {% raw
%}`}}`{% endraw %}, `<%` or `%>`. This includes
a JSON value typed into a parameter that happens to close two objects together: write a space between the brackets.

## Timers

A timer is an ISO 8601 duration such as `PT8H` or `P7D`, an ISO 8601 date and time, or a cycle written as `R`, an
optional count, a slash and a duration, such as `R3/PT1H`.

## Decision tables

Every cell of a decision table is read by the engine as FEEL, which the server states on each cell. Only a part of FEEL
can be written:

| Cell                                | What it may hold                                                                                                                                                                           |
|-------------------------------------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Input expression                    | One variable name                                                                                                                                                                          |
| Input entry                         | Empty or `-`, or one or more tests separated by commas, optionally inside `not(...)`: a value such as `"senior"`, `4` or `true`, a comparison such as `>= 4`, or a range such as `[1..10]` |
| Output entry and literal expression | One value: text in double quotation marks, a number, `true`, `false` or `null`                                                                                                             |

There are no functions, paths, contexts, loops or arithmetic.

## What cannot be deployed from elsewhere

A diagram exported from another tool with dollar expressions is refused and is not converted: rewrite its conditions in
words and bind its variables by name. A diagram downloaded from Jube holds conditions in words and will not run
unchanged in another engine.
