using System;
using System.Collections.Generic;

namespace Island.Domain.Gathering
{
    [Serializable]
    public sealed class HarvestMap
    {
        [Serializable]
        public struct Definition
        {
            public string id;
            public int wood, stone, grass, workMs, maxCuts;
        }

        [Serializable]
        public struct Node
        {
            public string id, definition;
            public int x, z;
        }

        public Definition[] definitions;
        public Node[] nodes;

        internal Dictionary<string, Definition> Resolve()
        {
            if (definitions == null || nodes == null || nodes.Length == 0)
                throw new ArgumentException("Missing harvest map");
            var types = new Dictionary<string, Definition>();
            foreach (var type in definitions)
            {
                if (string.IsNullOrWhiteSpace(type.id) || type.wood < 0 || type.stone < 0 || type.grass < 0 ||
                    (type.wood > 0 ? 1 : 0) + (type.stone > 0 ? 1 : 0) + (type.grass > 0 ? 1 : 0) != 1 || type.workMs <= 0 || type.maxCuts <= 0)
                    throw new ArgumentException("Invalid harvest definition " + type.id);
                types.Add(type.id, type);
            }
            var cells = new HashSet<(int, int)>();
            var result = new Dictionary<string, Definition>();
            foreach (var node in nodes)
            {
                if (string.IsNullOrWhiteSpace(node.id) || string.IsNullOrWhiteSpace(node.definition) ||
                    !types.TryGetValue(node.definition, out var type) || !cells.Add((node.x,node.z)))
                    throw new ArgumentException("Invalid harvest node " + node.id);
                result.Add(node.id, type);
            }
            return result;
        }
    }
}
