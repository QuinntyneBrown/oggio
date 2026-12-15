// L2-095: evaluate the dependency reports produced by locked restores.
// High or critical findings fail verification. A missing, empty or malformed
// report can never pass as clean.

const BLOCKING = new Set(['high', 'critical']);

function parse(text, kind) {
  if (typeof text !== 'string' || !text.trim()) throw new Error(`Empty ${kind}.`);
  try {
    return JSON.parse(text);
  } catch {
    throw new Error(`Malformed ${kind}.`);
  }
}

// Returns every reported NuGet vulnerability with blocking severity,
// from both top-level and transitive packages.
export function nugetFindings(text) {
  const report = parse(text, 'vulnerable package report');
  if (!Array.isArray(report.projects)) throw new Error('Malformed vulnerable package report.');
  const findings = [];
  for (const project of report.projects) {
    if (typeof project?.path !== 'string') throw new Error('Malformed vulnerable package report.');
    // Clean projects and frameworks omit the empty sections instead of listing them.
    if (project.frameworks === undefined) continue;
    if (!Array.isArray(project.frameworks)) throw new Error('Malformed vulnerable package report.');
    for (const framework of project.frameworks) {
      const groups = [framework?.topLevelPackages ?? [], framework?.transitivePackages ?? []];
      if (!groups.every(Array.isArray)) throw new Error('Malformed vulnerable package report.');
      for (const packages of groups) {
        for (const dependency of packages) {
          if (typeof dependency?.id !== 'string' || typeof dependency?.resolvedVersion !== 'string' ||
              !Array.isArray(dependency.vulnerabilities))
            throw new Error('Malformed vulnerable package report.');
          for (const vulnerability of dependency.vulnerabilities) {
            const severity = String(vulnerability?.severity ?? '');
            if (!BLOCKING.has(severity.toLowerCase())) continue;
            findings.push({
              project: project.path,
              id: dependency.id,
              version: dependency.resolvedVersion,
              transitive: dependency.transitive === true,
              severity,
              advisory: typeof vulnerability.advisoryurl === 'string' ? vulnerability.advisoryurl : '',
            });
          }
        }
      }
    }
  }
  return findings;
}

// Returns true when the npm audit report has no high or critical severity.
export function npmAuditPassed(text) {
  const report = parse(text, 'npm audit report');
  const vulnerabilities = report?.vulnerabilities;
  if (!vulnerabilities || typeof vulnerabilities !== 'object' || Array.isArray(vulnerabilities))
    throw new Error('Malformed npm audit report.');
  return !Object.values(vulnerabilities).some((entry) => BLOCKING.has(String(entry?.severity).toLowerCase()));
}
