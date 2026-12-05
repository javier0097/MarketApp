// PreToolUse hook for the qa-tester agent: it may read, edit and create QA reports only.
// Claude Code runs it before every Read, Edit and Write, passing the tool call as JSON on stdin.
// Exit code 0 lets the call through; exit code 2 blocks it and shows stderr to the agent.
// Anything unexpected blocks: a broken input must not open the code.
import path from "node:path";

const repoRoot = path.resolve(import.meta.dirname, "..", "..");

// The README describes how reports are handled; it is not a report
function isReport(filePath) {
  const relative = path
    .relative(repoRoot, path.resolve(repoRoot, filePath))
    .replaceAll("\\", "/")
    .toLowerCase();

  return (
    /^docs\/qa\/[^/]+\.md$/.test(relative) && relative !== "docs/qa/readme.md"
  );
}

function block(message) {
  process.stderr.write(message);
  process.exit(2);
}

try {
  let input = "";
  for await (const chunk of process.stdin) {
    input += chunk;
  }

  const filePath = JSON.parse(input).tool_input?.file_path;
  if (typeof filePath !== "string" || !isReport(filePath)) {
    block("Only QA reports can be used: docs/qa/*.md. The code is off limits.");
  }
} catch {
  block("The hook could not read the tool call, so it was blocked.");
}
