/** Reports every declared property that is missing from the required list of its object. */
export default function allPropertiesRequired(schemas, _options, context) {
  const results = [];

  const visit = (node, path) => {
    if (node === null || typeof node !== 'object') return;
    if (node.properties) {
      const required = new Set(node.required ?? []);
      for (const name of Object.keys(node.properties)) {
        if (!required.has(name)) {
          results.push({ message: `"${name}" is optional.`, path: [...path, 'properties', name] });
        }
      }
    }
    for (const [name, child] of Object.entries(node)) {
      if (name !== 'example' && name !== 'examples') visit(child, [...path, name]);
    }
  };

  visit(schemas, context.path);
  return results;
}
