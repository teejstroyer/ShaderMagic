using Godot;
using Lua;
using Lua.Standard;

public partial class SpellNode : Node3D
{
    public required int[] Id;
    public NodeType Type { get; set; }
    public bool Targetting { get; set; }
    public double Age { get; set; } = 0;
    public Vector3 StartPosition { get; set; }
    public Vector3 TargetPosition { get; set; }

    public LuaState? state;
    public LuaFunction? LuaUpdate;
    private LuaTable _node = new LuaTable();

    public SpellNode()
    {
        Position = new Vector3(0, 0, 0);
        StartPosition = new Vector3(0, 0, 0);
        TargetPosition = new Vector3(0, 20, 0);
    }

    public bool ExecutingExternalLua = false;
    public override void _Process(double delta)
    {
        base._Process(delta);

        Age += delta;

        //dont trigger another lua execution
        if(ExecutingExternalLua)
          return;

        ExecutingExternalLua = true;
        _ = Update(delta);
    }


    private async Task Update(double delta)
    {
      if (LuaUpdate is null)
      {
        GD.Print("HERE");
        ExecutingExternalLua = false;
        return;
      }

      _node["x"]= Position.X;
      _node["y"]= Position.Y;
      _node["z"]= Position.Z;
      _node["x0"]= StartPosition.X;
      _node["y0"]= StartPosition.Y;
      _node["z0"]= StartPosition.Z;
      _node["xt"]= TargetPosition.X;
      _node["yt"]= TargetPosition.Y;
      _node["zt"]= TargetPosition.Z;
      _node["age"]= Age;

      if (state is null)
      {
        //THROW
        return;
      }

      var result = await LuaUpdate.InvokeAsync(state, [_node]);
      if(result.Length >= 4)
      {
        Position += new Vector3(result[0].Read<float>(), result[1].Read<float>(), result[2].Read<float>())
          * result[3].Read<float>() * ((float)delta);
      }

      ExecutingExternalLua = false;
      GD.Print($"Position: {Position}");
    }
}

