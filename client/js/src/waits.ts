/** Waits for the given number of ticks, in a server side function. The compiler
 * compiles a call to a wait the server makes. Called in any other code, it throws. */
export function waitTicks(_ticks: number): void {
  throw new Error("waitTicks can only be called in a server side function");
}

/** Waits until a condition holds, in a server side function. The server evaluates the
 * condition in each tick. A timeout of 0 waits for as long as it takes, and a function that
 * times out fails. Called in any other code, it throws. */
export function waitUntil(_condition: () => boolean, _timeoutTicks = 0): void {
  throw new Error("waitUntil can only be called in a server side function");
}
