---
name: apply-ui-layout
description: Build a layout slice in the Blazor web app - a slice with a screen but no command, read model or processor - by turning its screen into the app's layout, menu and theme. Use instead of build-ui-state-change and build-ui-state-view for such a slice.
---

# Apply the layout

The screen of a layout slice shows what is around every page: the name of the app, the menu, the header, the colors. This skill is the only one that changes
these files:

| File | What it holds |
|---|---|
| `Helpdesk.Web/Components/Layout/MainLayout.razor` | The layout of the server pages, with the menu |
| `Helpdesk.Web.Client/Layout/BrowserLayout.razor` | The layout of the `browserClient` pages. Plain HTML: only links work in it |
| `Helpdesk.Web.Client/Layout/HelpdeskTheme.cs` | Colors, font and corners of both |

There is one layout for the whole app. If the board has layout slices for several actors or chapters, build the one you were given, and say in your reply
which pages it changes. Build a second layout only when a UI prompt asks for one: a new file next to `MainLayout.razor`, chosen with `@layout` on
the pages it is for.

## Step 1 — Read

1. Check that `commands`, `readmodels` and `processors` are empty. If not, use the other build skills.
2. Get the screen with `mcp__eventmodelers__get_node`: the mockup is `meta.pages[0]`, unless a UI prompt names another page. Read its bubbles too.
3. Read `codeGen.uiPrompts`. They win over the mockup and over this skill. Apply each one, and say how.
4. Read the `learn-styleguide` skill. Its colors and fonts win over the mockup's.

## Step 2 — Sort the parts of the mockup

| Part | Becomes |
|---|---|
| The place for the page: `data-em-slot="content"`, `<main>`, or the largest area | `@Body`, inside the `ErrorBoundary` that is there |
| Menu | `MudDrawer` with `MudNavMenu` for a side menu, links in the `MudAppBar` for a top menu. The entries come from step 3 |
| Logo and name | The start of the `MudAppBar` |
| User name, picture, sign-out | Leave it out while the app has no sign-in, and say so |
| The page's own title | Leave it out. Every page has its own |
| Footer and fixed links | Keep the texts. Leave out a link that leads nowhere, and say so |
| Numbers, badges, names | Samples. A layout has no data, so leave them out and say so |

## Step 3 — The menu

The mockup shows how the menu looks. Its entries are often only placeholders, so they come from the pages that exist.

1. List the pages: search both projects for `@page`. Candidates are pages without a required route parameter.
2. Match the captions of the mockup with the titles of these pages. Where most match, keep the mockup's order and captions, and leave out entries
   without a page. Where few match, use the pages' titles instead: start page first, then lists, then forms.
3. Every entry leads to the address in the page's `@page` line. Use `Match="NavLinkMatch.All"` where another page's address starts the same way.
4. Say which captions had no page. Later slices add their own link.

## Step 4 — Build

- Change the existing files; don't start over. `MainLayout` keeps its four MudBlazor providers, the `ErrorBoundary` and the menu button for small
  screens.
- Give `BrowserLayout` the same bar and theme. It can't open and close a menu, so show its links in the bar or leave them out. Keep the `browser-page`
  and `browser-page-loading` elements around `@Body` and their style sheet: without them, the page is blank while it starts.
- Colors, font and corners go into `HelpdeskTheme`, not into the components.
- Don't load a CSS framework and don't write CSS that imitates the mockup.

## Step 5 — Check

```bash
dotnet build ../../Helpdesk.slnx --nologo -v q
dotnet test --project ../../tests/Web/Helpdesk.Web.Tests.csproj --no-build
```

Run all web tests, because every page is affected. Each layout has exactly one `@Body`, and every menu link leads to an existing page. Then run
`npx @eventmodelers/cli ui-baseline record` and go on with the next step of `.build-kit/CLAUDE.md`.

These checks don't show how it looks. Say in your reply that someone has to look at it in a browser, at full width and on a small screen.

## Report

Say: each UI prompt and what you did for it, the menu entries and where they came from, what you left out, and which pages are affected.
