---
name: init-style-guide
description: Collect the style guide of the web app - brand colors, CSS, design tokens, documents - from the user and save it unchanged for learn-styleguide, so the UI skills follow it. Use when the user gives a style guide or wants to add to it.
---

# Save a style guide

This skill only saves material. It changes no page.

1. **Ask what there is**, unless the user already gave it: a CSS file, a brand document, colors or fonts as text, or the address of a style guide. Fetch only an
   address the user gave. If there is nothing, stop, and don't create empty files.
2. **Save each item unchanged** in `.claude/skills/learn-styleguide/references/`, with a name that says what it is, such as `brand-colors.css`. Don't
   shorten or complete it. Text from the chat and pages from the web get one line at the top with the source and the date. Never overwrite
   a file without asking. Don't save passwords or keys that are in the material; tell the user instead.
3. **Update the list** under `## References` in `.claude/skills/learn-styleguide/SKILL.md`: one line per file with what is in it. Leave the rest of that
   file alone.
4. **Say what was saved.** Also say that pages that already exist don't change by themselves. Colors, font and corners of all pages are in
   `Helpdesk.Web.Client/Layout/HelpdeskTheme.cs`; offer to apply them there.
