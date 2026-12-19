import { Client, onStart } from "@vera20k/sdk/client";

// Runs once when the match interface is ready.
onStart((): void => {
  Client.log("Hello from my first client module!");
});
