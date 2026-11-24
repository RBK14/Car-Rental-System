import { defineConfig } from 'orval';

/**
 * The backend allows numbers as strings when reading JSON, so its OpenAPI document types every number as
 * `integer | string` with a pattern. The API always writes numbers as numbers, so the generated client uses `number`.
 */
function numbersAsNumbers<T>(spec: T): T {
  const visit = (node: unknown): void => {
    if (Array.isArray(node)) {
      node.forEach(visit);
      return;
    }
    if (typeof node !== 'object' || node === null) {
      return;
    }

    const schema = node as Record<string, unknown>;
    const type = schema['type'];
    if (
      Array.isArray(type) &&
      type.includes('string') &&
      (type.includes('integer') || type.includes('number'))
    ) {
      const types = type.filter((item) => item !== 'string');
      schema['type'] = types.length === 1 ? types[0] : types;
      delete schema['pattern'];
    }

    Object.values(schema).forEach(visit);
  };

  visit(spec);
  return spec;
}

const output = {
  client: 'angular',
  mode: 'tags-split',
  // Header parameters (e.g. Idempotency-Key) become arguments of the generated methods.
  headers: true,
  clean: true,
  // Reads go through signal-based resources (web/AGENTS.md, "Stan i dane"): generate httpResource functions next to
  // the HttpClient services used for mutations.
  override: { angular: { retrievalClient: 'both' } },
} as const;

export default defineConfig({
  // Endpoints the backend has.
  api: {
    input: {
      target: '../backend/src/CarRental.Api/openapi.json',
      override: { transformer: numbersAsNumbers },
    },
    output: {
      ...output,
      target: 'src/app/api/generated',
      schemas: 'src/app/api/generated/model',
    },
  },
  // Working contract of endpoints the backend does not have yet (api-draft/openapi.draft.yaml).
  draft: {
    input: { target: 'api-draft/openapi.draft.yaml' },
    output: {
      ...output,
      target: 'src/app/api/draft',
      schemas: 'src/app/api/draft/model',
    },
  },
});
