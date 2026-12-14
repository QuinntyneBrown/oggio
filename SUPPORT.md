# Getting help with Oggio

For setup or usage questions, start with the [quickstart](README.md#local-use)
and the checks below. If you still need help, [search the issue tracker](https://github.com/QuinntyneBrown/oggio/issues)
or [open an issue](https://github.com/QuinntyneBrown/oggio/issues/new/choose).
For a security or privacy incident, follow [SECURITY.md](SECURITY.md).

## Manual setup

To run without the launcher, use two terminals at the repository root.
Start the API in the first terminal.

```sh
dotnet run --project backend/src/Oggio.Api -- --Samples=true
```

Start Angular in the second terminal and open [localhost:4200](http://localhost:4200).

```sh
npm ci --prefix frontend
npm start --prefix frontend
```

Use Ctrl+C in each terminal and close any tabs you opened yourself.
The addresses below are the defaults. With `./start`, use the ports printed
by the launcher and check `.oggio/api.log`, `.oggio/frontend.log` and
`.oggio/browser.log` if startup fails.

## Local development

| Symptom | What to check |
| --- | --- |
| The .NET SDK cannot be found | Run `dotnet --version` from the repository root. Install the SDK specified by [global.json](global.json) on your PATH or under `.dotnet/`. |
| The page reports that Oggio is unavailable | Start the API and check that [health](http://localhost:5080/health) returns `Healthy`. In Development, the [OpenAPI document](http://localhost:5080/openapi/v1.json) lists the routes. |
| The app opens a new household | Use [localhost:4200](http://localhost:4200) in the original browser profile. The [development proxy](frontend/proxy.json) keeps requests on that origin. Switching hosts or clearing cookies breaks access. |
| Discovery ran but the app shows samples | Restart the API with `dotnet run --project backend/src/Oggio.Api`. The development sample switch replaces the database listings. |

In Development the API applies migrations at startup. By default the API
and discovery job share `oggio.db` in the operating system’s local application
data directory. To use a different SQLite file, set the `LocalDatabase`
environment variable to the same absolute path in both terminals.

## Understanding a pick

- **Nothing today.** The nearby count includes listings within the travel
  limit before age, schedule and verification checks. Check tomorrow in
  **Ahead** and see the [quiet-day walkthrough](docs/test-plans/nothing-today.md).
- **A listing appears in Ahead only.** Today needs a matching recheck on the
  household’s local day and enough time to get there. See the
  [forecast guide](docs/test-plans/week-ahead.md) and [refresh rules](docs/sources.md).
- **A plan changed the results.** A weekly commitment can rule out a pick
  for the entire household. Try the [travel and plan example](docs/test-plans/picks-adjust.md)
  or see [how Oggio explains a pick](docs/test-plans/see-why-it-fits.md).

## Changing an answer

Select a row in **Household**. **Continue** saves the answer and **Back**
discards the edit. Select **Skip this question** to remove a faith preference.

Use **You → Who’s at home?** to add or remove people. Under **Partner** or
**Children**, use **Other answers** to edit ages and interests. Complete any
new questions to resume picks. Choose **Getting about → Travel limit** to
change how far you can travel. See the [editing walkthrough](docs/test-plans/change-an-answer.md).

## Reporting a problem

Include the affected screen, steps, expected result, actual result and
browser or operating system. For a missing pick, include the local date,
time zone, travel limit and whether you used sample or public listings.
A fictional example is enough. Remove real household details, cookies and
secrets from screenshots, logs and error messages before sharing them.
