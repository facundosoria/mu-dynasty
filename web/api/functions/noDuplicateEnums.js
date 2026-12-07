/** Reports every inline enum whose values were already declared somewhere else. */
export default function noDuplicateEnums(document) {
  const seen = new Map();
  const results = [];

  const visit = (node, path) => {
    if (node === null || typeof node !== 'object') return;
    if (Array.isArray(node.enum)) {
      const key = JSON.stringify([...node.enum].sort());
      const first = seen.get(key);
      if (first) {
        results.push({ message: `This enum repeats ${first}; use a $ref.`, path });
      } else {
        seen.set(key, path.join('.'));
      }
    }
    for (const [name, child] of Object.entries(node)) {
      if (name !== 'example' && name !== 'examples') visit(child, [...path, name]);
    }
  };

  visit(document, []);
  return results;
}
