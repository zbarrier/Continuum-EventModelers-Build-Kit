---
name: learn-styleguide
description: The style guide of the web app. Read it before you build or change a page, component or layout in src/Web. Filled by init-style-guide.
---

# Style guide

## References

_None yet. Use `init-style-guide` to add one._

## How to use it

- Read the files listed above that matter for the task: colors and fonts before styling, a document about wording before writing texts.
- The style guide wins over the styling in a mockup. The mockup still decides the structure, fields and texts.
- Use it through MudBlazor: colors, fonts and corners in `Helpdesk.Web.Client/Layout/HelpdeskTheme.cs`, the rest with component parameters. Don't
  load its CSS into the app, unless the user asks for it.
- If it says nothing about a question, stay with the theme and MudBlazor's defaults. Don't invent a brand rule.
- Never change what the user gave. Only `init-style-guide` writes here.
