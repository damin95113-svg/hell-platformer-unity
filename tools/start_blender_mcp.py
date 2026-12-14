import addon_utils
import bpy

addon_utils.enable("blender_mcp", default_set=False)
preferences = bpy.context.preferences.addons["blender_mcp"].preferences
preferences.bind_address = "127.0.0.1"
preferences.allow_remote_connections = False
result = bpy.ops.blendermcp.start_server()
if "FINISHED" not in result:
    raise RuntimeError(f"Blender MCP did not start: {result}")

