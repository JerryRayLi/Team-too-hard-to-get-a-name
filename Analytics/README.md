# Level analytics

Open `index.html` in a browser. No installation, build, or server is required.

The dashboard reads the team's `analytics_events` format and provides four charts:

1. Deaths per completion by level, as a box plot, with a total-deaths bar view.
2. Completion time by level, in seconds, as a box plot.
3. Levels where respondents most wanted to give up (35 eligible responses from 57 submissions).
4. Self-reported understanding through death (all 57 responses, including 4 unable-to-judge or not-applicable answers).

Use **Load database** to read the configured Firebase event collection and **Import JSON** for an exported snapshot. The reviewed English survey aggregates in `survey-data.js` load automatically for charts 03 and 04. **Sample data** loads the two records supplied by the team: Level03 has 6 deaths and a 48.37-second completion; Level04 was skipped. Samples are labeled on the page.

## Connect data

`firebase-reader.js` contains the team's database URL. The button makes one GET request to `/analytics_events.json`, with a 15-second timeout. It does not authenticate, write data, or poll automatically. If the database requires authentication, connect the team's approved reader to `setData()` or import an exported JSON snapshot. Read failures preserve the previous chart.

Pass a complete snapshot each time; it replaces the previous snapshot:

```js
// Full database export or a bare event collection both work.
PlaytestDashboard.setData({ analytics_events: events }, { source: 'Team analytics' });
PlaytestDashboard.setData(events, { source: 'Team analytics' });
```

Call after the scripts load. Connection code can listen for `playtest-dashboard-ready`. For a child-added subscription, collect events by ID before passing the complete collection; this API does not append individual events.

Survey totals have a separate input because `level_result` events contain no survey-answer fields. Pass reviewed aggregates in this shape:

```js
PlaytestDashboard.setPreferences({
  denominators: { giveUp: 35, learnThroughDeath: 57 },
  dislikes: [/* give-up categories: { level_name, votes: responseCount } */],
  favorites: [/* learning categories: { level_name, votes: responseCount } */]
});
```

Counts must be nonnegative integers. Duplicate category names are combined. Percentages are calculated from each chart's eligible-response denominator.

### Survey sources

Chart 03 uses `source-data/01_give_up_levels_data.csv`: 35 eligible answers, after excluding 15 unidentifiable levels and 7 answers with no give-up point. Chart 04 combines `source-data/03_learning_through_death_data.csv` with the four source answers recorded in `source-data/excluded_responses_audit.csv` as unable to judge or not applicable, so all 57 Beta feedback submissions remain visible. Both charts use one category per displayed response.

## Calculation rules

- Only `level_result` events are used. Completed results supply death and time metrics; skipped `-1` values are excluded and shown as missing samples.
- `hint_triggered` events record the level, death count, elapsed time, and hint threshold when a staged hint first appears. Final `level_result` events also include `hint_trigger_count` and the highest `hint_threshold`, so behavior before and after hints can be compared without changing the existing completion charts.
- `taunt_triggered` events are used outside the four INITIATION levels. They record presentation timing without claiming that the player received gameplay help; these events do not increase the final result's hint count.
- By default, each session, level, and version contributes its first completion, ordered by visit number and then timestamp. **All completions** includes repeat completions.
- Versions are separate by default. Select **All versions** to combine them explicitly.
- Deaths must be nonnegative integers; durations must be nonnegative finite numbers. Zero is valid. The two metrics have separate sample counts.
- Deaths and completion time use medians and box plots rather than means, so one stuck player does not distort a level. The box spans Q1–Q3 (linear interpolation, as in Excel `QUARTILE.INC`), the line and label show the median, and whiskers reach the furthest values within 1.5 × IQR. Values beyond the whiskers are red outliers; they are kept, not removed.
- Every sample is drawn as a point. Levels with fewer than 5 samples show points and the median only, because quartiles of so few values are not meaningful. The axis is scaled to the whiskers; outliers above it are pinned to the top edge with their value.
- No valid samples are shown as **No sample**, rather than zero. Sessions may include repeat players. Duration uses the value reported by the game.
- Personal-best flags do not filter the dataset. Replacing a snapshot does not add its counts again. Duplicate events with different IDs still require upstream deduplication.
- Missing survey data is shown as an empty state. No player data or survey counts are invented.

## Files and checks

- `analytics.js`: parsing, filters, aggregation, box-plot statistics (`describe`), and preference totals.
- `dashboard.js`: SVG box plots and bar charts, imports, controls, and `PlaytestDashboard` API.
- `firebase-reader.js`: explicit Firebase GET reader.
- `sample-data.js`: the team's two example records.
- `index.html`, `styles.css`: page and responsive layout.

Run the data tests with Node.js:

```sh
node --test --test-isolation=none analytics.test.cjs firebase-reader.test.cjs
```

For optional browser checks, install Playwright and its Chromium browser, then run `node browser-check.cjs`. The script also accepts an installed Playwright module path and a Chrome executable path. It uses an isolated temporary browser profile and writes desktop/mobile previews.

See `VALIDATION.md` for the test results. Database responses in the automated checks are mocked; live database access and survey collection are outside these checks.
