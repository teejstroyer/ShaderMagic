using Godot;
using Lua;
using Lua.Standard;
using System;
using System.Collections.Concurrent;

public partial class Spell : Node3D
{

    [Export]
    public required PackedScene SpellNodeScense { get; set; }

    private ConcurrentBag<SpellNode> SpellNodes { get; set; } = [];

    private string PlayerScript = @"
      -- Returns spell node grid size N
      -- Where grid size is NxNxN
      function setup()
        return 3
      end

      -- Specify Nodes magic type and whether or not the node tracks the target
      -- Updating target costs more mana
      function type(x, y, z)
        return 'WATER', true
      end

      -- Used for specifying movement direction (x,y,z), and speed [0-10] of node
      -- Note: Large changes in movement direction cost mana
      function update(node)
        gdprint((node.age))

        return 1, 0, 0, 1
      end";

    public override async void _Ready()
    {
        base._Ready();

        var state = LuaState.Create();
        state.OpenStandardLibraries();
        // Define gdprint AFTER DoFileAsync, as it may reset the environment.
        state.Environment["gdprint"] = new LuaFunction((context, buffer, ct) =>
            {
                GD.Print(context.GetArgument(0));
                return new(0);
            });
        await state.DoStringAsync(PlayerScript);

        var setup = state.Environment["setup"].Read<LuaFunction>();
        var type = state.Environment["type"].Read<LuaFunction>();
        var update = state.Environment["update"].Read<LuaFunction>();

        var setupResults = await setup.InvokeAsync(state, []);
        int size = setupResults[0].Read<int>();

        GD.Print("Size" + size);

        for (int x = 0; x < size; x++)
        {
            for (int y = 0; y < size; y++)
            {
                for (int z = 0; z < size; z++)
                {
                    var typeResults = await type.InvokeAsync(state, [x, y, z]);

                    var nodeType = Enum.Parse<NodeType>(typeResults[0].Read<string>());
                    var tracking = typeResults[1].Read<bool>();

                    var newNode = SpellNodeScense.Instantiate<SpellNode>();

                    newNode.Id = [x, y, z];
                    // This is the C# 'with' expression syntax.
                    newNode.Position = Position with
                    {
                        X = Position.X + x * 0.25f,
                        Y = Position.Y + y * 0.25f,
                        Z = Position.Z + z * 0.25f
                    };

                    newNode.StartPosition = Position;
                    newNode.state = state;
                    newNode.LuaUpdate = update;
                    AddChild(newNode);
                    SpellNodes.Add(newNode);
                }
            }
        }
    }
}


public enum NodeType
{
    WATER,
    FIRE,
    HEAL,
    LIGHT,
    DARK
}
