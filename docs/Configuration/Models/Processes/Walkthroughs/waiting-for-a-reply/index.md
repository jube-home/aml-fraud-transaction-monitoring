---
layout: default
title: Waiting for a Reply
nav_order: 2
parent: Walkthroughs
grand_parent: Processes
---

# Waiting for a reply

## The situation

Some processes ask a customer or a colleague for something and then wait, for example *Request information*, *Source of
funds request*, *Periodic KYC refresh* and *Chargeback handling*. A person cannot press a button to supply the reply,
because the reply comes from outside. This walk shows how the reply gets in, how a person knows what the process is
waiting for, and what happens if nobody answers.

The scenario page [Request information and wait for the reply](../../Scenarios/request-information-reply/index.md) holds
the demonstration case, `PRC-CLOSE-3`, and the exact buttons.

## Who does what

| Step | Who                            | What they do                                                                                                  | What appears, and when                                                                                                                                                            |
|------|--------------------------------|---------------------------------------------------------------------------------------------------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| 1    | `Administrator`                | Starts *Request information* from **Decide**, **Start a process**, and completes **Ask for the information**. | The process moves to a wait. The case card reads *Waiting for a reply: Reply received* and, under it, *Add a note to the case when the reply arrives and the process carries on.* |
| 2    | Anyone with access to the case | When the reply arrives, adds a note to the case.                                                              | A note is the *information received* message. The process wakes the moment the note is saved.                                                                                     |
| 3    | `Administrator`                | Looks at the case.                                                                                            | The **Next step** card *Review the reply* appears without a refresh.                                                                                                              |
| 4    | `Administrator`                | Completes the review.                                                                                         | If the reply answers the question the process ends at *Reviewed*, otherwise it asks again with *Chase the information*.                                                           |

## If nobody answers

Every reply wait has a timer beside it: three days for *Request information*, five for *Source of funds request*,
fourteen for *Periodic KYC refresh* and *Chargeback handling*. When the timer runs out the process creates a chase task
for a person and ends when it is done. These timers are real time, so a demonstration finishes by adding the note
instead; the timer branches are listed as not walked in the [scenario table](../index.md).

## Where to look afterwards

The instance page under **Process instances** shows which of the two events woke the process, the note or the timer.

## Walk record

See the [scenario table](../index.md).
