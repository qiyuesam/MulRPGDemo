# Windows 任务界面热更新

项目使用腾讯 xLua 2.1.16（Lua 5.3）和 Unity AssetBundle。Windows x64 客户端内置默认 Lua，任务显示顺序沿用原版。样例补丁会把可交付任务排在最前，其次是进行中和可接取的任务。[xLua 官方发行](https://github.com/Tencent/xLua/releases/tag/2.1.16_android_16kb)

## 构建和发布

1. 编辑 `Assets/HotUpdate/QuestUiPatch.bytes` 中的 Lua 源码。`sort_priority(quest_id, status)` 返回整数，较小的值排在前面，相同值沿用原顺序。可用状态为 `Available`、`Active`、`ReadyToTurnIn`、`Completed`、`Failed` 和 `Abandoned`。脚本可以使用 Lua 语法和局部值。
2. 在 Unity 选择 **Tools → 热更新 → 构建 Windows 任务补丁**。产物位于 `Builds/HotUpdate/Windows64/`。
3. 将 `quest-ui-<sha256>.bundle` 上传到可信的 HTTPS 发布目录，再将 `quest-ui.json` 上传到同一目录。为清单配置重新验证缓存，保留历史包和对应的清单，可用上一版清单回滚。客户端检查清单兼容版本、包大小和 SHA-256。
4. 正式构建客户端前新建 `Assets/Resources/HotUpdate/ManifestUrl.txt`，填入 `quest-ui.json` 的 HTTPS 地址。客户端每次启动时先尝试已验证缓存，再在后台检查清单。未配置地址时使用内置脚本。

## 本机验证

现有 Windows 客户端可用 `-hot-update-manifest` 指定本机清单。命令适用于客户端或 Unity Editor，路径请替换为本机实际路径。

```powershell
& '.\MulRPGDemo.exe' -hot-update-manifest 'file:///E:/Unity%20Program/MulRPGDemo/Builds/HotUpdate/Windows64/quest-ui.json'
```

再次构建补丁后重新启动同一个客户端即可看到新版顺序。保持启动参数并临时移走清单，可验证离线仍能使用已验证的缓存。使用新的本机清单路径可验证首次启动的内置回退。
