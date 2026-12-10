# QuickOpenScene

把 Unity 项目中散落在不同目录的场景集中到一个可搜索、可分组的面板里，避免反复打开 Project 窗口查找 `.unity` 文件。选择场景即可切换，支持拖拽添加、目录同步、排序、复制路径与丢失恢复。

[![Version](https://img.shields.io/badge/version-2.0.0-green.svg)](https://github.com/BoyceLig/QuickOpenScene/releases)
[![Unity](https://img.shields.io/badge/Unity-2019.4%2B-blue.svg)](https://unity.com/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://github.com/BoyceLig/QuickOpenScene/blob/main/Assets/QuickOpenScene/package.json)
[![Releases](https://img.shields.io/badge/Releases-下载-blue.svg)](https://github.com/BoyceLig/QuickOpenScene/releases)
[![QQ群](https://img.shields.io/badge/QQ%E7%BE%A4-203418914-blue.svg)](https://jq.qq.com/?_wv=1027&k=7ap29Woh)

## 目录

- [为什么选择 QuickOpenScene](#why)
- [安装](#install)
- [快速上手](#quick-start)
- [功能指南](#features)
- [数据存储](#storage)
- [界面预览](#preview)
- [视频演示](#video)
- [常见问题](#faq)
- [更新日志与反馈](#support)

<a id="why"></a>

## 为什么选择 QuickOpenScene

- **更快切换场景**：常用场景集中展示，单击打开，不再依赖 Project 窗口逐级查找。
- **2.0.0 全新界面**：标题概览、搜索、分组工具栏、场景列表和状态栏分区清晰，适配 Unity 深浅主题。
- **批量整理场景**：拖拽 `.unity` 文件、按目录添加、按目录创建分组，重复场景自动去重。
- **分组与目录同步**：可为分组绑定目录，并选择“增加”或“同步”模式，目录变化后一键刷新。
- **场景改名也不丢失**：优先使用 GUID 找回场景，路径变化时自动更新记录；资源真正丢失时再提示处理。
- **安全操作**：删除的是插件配置，不会删除场景源文件；切换前会提示保存当前场景，播放模式下会阻止切换。

<a id="install"></a>

## 安装

支持 Unity 2019.4 及以上版本，无额外依赖。选择以下任意一种方式即可。

### 方式一：通过 Git URL 安装（推荐）

1. 打开 `Window > Package Manager`
2. 点击左上角 `+`
3. 选择 `Add package from git URL...`
4. 输入：

```text
https://github.com/BoyceLig/QuickOpenScene.git?path=Assets/QuickOpenScene
```

### 方式二：通过 OpenUPM 安装

在工程的 `Packages/manifest.json` 中加入：

```json
{
  "scopedRegistries": [
    {
      "name": "OpenUPM",
      "url": "https://package.openupm.com",
      "scopes": [
        "com.boycelig.quickopenscene"
      ]
    }
  ]
}
```

然后在 Package Manager 的 `My Registries` 中找到 **Quick Open Scene** 并安装。

### 方式三：安装 unitypackage

从 [Releases](https://github.com/BoyceLig/QuickOpenScene/releases) 下载 `.unitypackage`，导入到你的 Unity 工程。

### 方式四：手动复制

下载仓库，将 `Assets/QuickOpenScene` 目录复制到你的 Unity 工程 `Assets` 下。

<a id="quick-start"></a>

## 快速上手

1. 打开主窗口：`Tools > Quick Open Scene > 快速打开场景`
   - Windows 快捷键：`Ctrl + Alt + X`
   - macOS 快捷键：`Command + Option + X`
2. 添加场景：
   - 把 `.unity` 文件拖入主窗口；
   - 在 Project 窗口中右键目录或场景，选择 `Assets/Tools/Quick Open Scene/添加当前目录场景或此场景到当前分组`；
   - 在主窗口标签页右键，选择 `添加当前场景到当前分组`。
3. 单击场景行即可打开场景。
4. 需要分类管理时，点击分组工具栏的 `+` 新建分组，或右键目录直接创建并同步一个目录分组。

<a id="features"></a>

## 功能指南

### 主界面

| 区域 | 说明 |
| --- | --- |
| 标题区 | 显示插件名称、简短说明和当前视图下的场景数量。 |
| 搜索框 | 按场景名过滤，不区分大小写，支持空格分隔的多个关键词。 |
| 分组工具栏 | 切换分组，新建 / 刷新 / 编辑 / 删除分组。按钮会根据当前分组状态自动启用或禁用。 |
| 列表标题 | 显示当前分组场景数量，并支持“默认排序”和“命名排序”。 |
| 场景列表 | 单击打开场景；右键打开更多操作；垃圾桶图标移除配置。 |
| 状态栏 | 显示当前版本；发现新版本时可点击进入关于面板查看更新日志与下载地址。 |

### 添加场景

| 方式 | 适用场景 |
| --- | --- |
| 拖入主窗口 | 快速把一个或多个 `.unity` 文件加入当前分组。 |
| 目录 / 场景右键 | 将选中目录下的全部场景，或选中的单个场景加入当前分组。 |
| 全局添加 | 通过 `Assets/Tools/Quick Open Scene/添加所有场景到当前分组` 添加 `Assets` 下所有场景。 |
| 目录建组 | 通过 `Assets/Tools/Quick Open Scene/以当前目录为分组创建并同步场景` 创建绑定该目录的分组。 |
| 当前场景 | 在主窗口标签页右键，把当前已保存场景加入当前分组。 |

添加时会自动按 GUID 去重；重复添加同一场景不会产生多条记录。

### 分组管理

- **所有**：汇总显示所有分组中的场景。
- **新建分组**：可设置分组名，并可选择绑定一个目录。
- **绑定目录**：
  - `增加`：保留已有记录，并把目录里新出现的场景追加进来。
  - `同步`：以目录当前内容为准重建分组场景列表。
- **刷新**：当分组绑定了目录时，工具栏的刷新按钮可用；会按绑定路径刷新场景信息。
- **编辑 / 删除**：可修改分组名、绑定路径和同步模式；删除分组只会删除插件配置，不会删除 `.unity` 文件。

### 场景操作

单击场景行直接打开场景。右键场景行可使用：

- 复制场景名字
- 复制场景路径
- 添加到当前场景（附加模式打开）
- 跳转到当前场景（在 Project 窗口中定位）
- 删除当前场景配置
- 复制场景到其他分组

每行右侧的垃圾桶按钮可以快速从当前分组移除场景；在“所有”视图下删除时会弹出确认提示。

### 搜索与排序

- 搜索按场景名匹配，不区分大小写。
- 多个关键词用空格分隔，例如 `boss level 02` 会同时匹配包含这三个片段的场景名。
- 匹配到的场景名会高亮显示，不匹配的场景行会灰显且不可点击。
- 排序支持“默认排序”和“命名排序”。
- 拖拽排序仅在**具体分组**且使用**默认排序**时可用；在“所有”视图或命名排序下会禁用。

### 刷新与场景恢复

插件同时记录场景的 GUID 和路径：

- 场景被重命名或移动后，会优先通过 GUID 找回并更新路径与名称。
- GUID 失效但原路径仍存在时，会按路径重新获取 GUID。
- 场景确实不存在时，点击打开会提示是否删除这条配置。

切换场景前会检查未保存的修改并询问是否保存；如果编辑器正在播放，会阻止切换并给出提示。

<a id="storage"></a>

## 数据存储

配置保存在工程内的用户设置文件中：

```text
UserSettings/QOSUserSettings.asset
```

该文件只保存场景分组与场景引用，不保存场景内容；插件删除场景配置时不会删除磁盘上的 `.unity` 文件。

<a id="preview"></a>

## 界面预览

<details>
<summary>展开查看预览图</summary>

![QuickOpenScene 预览](https://user-images.githubusercontent.com/49801599/213752831-d17b0afd-27a5-4c6e-8c4d-645dc5a19d81.png)

![QuickOpenScene 预览](https://user-images.githubusercontent.com/49801599/212937389-640512db-5779-4660-b09d-ec27ce2bf3fd.png)

![QuickOpenScene 预览](https://user-images.githubusercontent.com/49801599/212937454-86266e60-cfd8-4095-977c-4a05a86bf26f.png)

![QuickOpenScene 预览](https://github.com/user-attachments/assets/333401c8-03a4-426b-a766-c2cdfbb81464)

</details>

<a id="video"></a>

## 视频演示

- [哔哩哔哩：Unity 快速打开场景工具](https://www.bilibili.com/video/BV1X84y1b7nU)
- [YouTube：QuickOpenScene](https://youtu.be/56LnPIqwjl0)

<a id="faq"></a>

## 常见问题

**快捷键没有反应？**

主窗口也可以从 `Tools > Quick Open Scene > 快速打开场景` 打开。如果 `Ctrl + Alt + X` 与其他插件冲突，请使用菜单入口。

**为什么不能拖拽排序？**

拖拽排序只在具体分组且使用“默认排序”时可用。切换到“所有”视图或“命名排序”时会禁用拖拽，避免把顺序写回错误的列表。

**场景文件移动或重命名后怎么办？**

插件会优先用 GUID 找回场景并自动更新记录；如果 GUID 和路径都失效，会提示是否删除这条配置。

**为什么全局添加没有包含 Packages 里的场景？**

插件只管理 `Assets` 目录下的场景，避免误把包只读资源加入配置。

**配置文件在哪里？**

位于 `UserSettings/QOSUserSettings.asset`。如果文件损坏或丢失，重新打开插件会生成默认配置。

<a id="support"></a>

## 更新日志与反馈

- [更新日志](https://github.com/BoyceLig/QuickOpenScene/blob/main/Assets/QuickOpenScene/ChangeLog.txt)
- [提交 Issue](https://github.com/BoyceLig/QuickOpenScene/issues)
- [下载最新版本](https://github.com/BoyceLig/QuickOpenScene/releases)
- QQ 群：203418914

![QuickOpenScene 反馈群二维码](https://user-images.githubusercontent.com/49801599/213752240-a86999c1-b63d-42fc-aa81-d909297ed442.png)

## 许可证

QuickOpenScene 使用 [MIT License](https://github.com/BoyceLig/QuickOpenScene/blob/main/Assets/QuickOpenScene/package.json) 发布。
