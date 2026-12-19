import { Every, budgetLeft, log, onFrame, onScenarioStart } from "@vera20k/sdk";

// Runs once when this bot seat enters the match.
onScenarioStart((): void => {
  log("Hello from my first bot!");
});

// Keep bot work bounded and deterministic. Replace this with your strategy.
onFrame(new Every(15), (): void => {
  if (budgetLeft() < 1000) return;
  // Query the bot seat and issue only commands allowed for that seat here.
});
