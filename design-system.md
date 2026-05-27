# 仙途修真 · Dark Luxury 设计系统

> **版本**：与根目录 [`VERSION`](VERSION) 同步  
> **WPF 令牌单源**：[`src/Xiuxian.Desktop/Themes/DarkLuxury.xaml`](src/Xiuxian.Desktop/Themes/DarkLuxury.xaml)  
> **交付形态**：仅 **一个 `Xiuxian.exe`**，无 Node/npm/Web 独立工程

本文件是 WPF 管理台换肤与后续 UI 迭代的**共用设计记忆**：实现时只引用语义资源键，不复制魔法颜色。

---

## 1. 设计令牌（必须遵守）

| 语义 | 资源键 | 值 | 用途 |
|------|--------|-----|------|
| 应用背景 | `Brush.Background` | `#0a0a0a` | 窗口根、日志区底色 |
| 卡片 / 面板 | `Brush.Card` | `#0f1011` | 指标卡、表格容器、顶栏 |
| 边框 | `Brush.Border` | `#14FFFFFF`（约 8% 白） | 分区线；禁止高饱和描边 |
| 正文 | `Brush.Foreground` | `#EDEDED` | 标题、表格主文字 |
| 弱化 | `Brush.MutedForeground` | `#A1A1AA` | 说明、表头、占位 |
| 主色 | `Brush.Primary` | `#7C86FF` | 主 CTA、当前导航、焦点 |
| 危险 | `Brush.Destructive` | `#F87171` | 危险区、错误提示（小面积） |
| 成功 | `Brush.Success` | `#34D399` | 连接状态等正向提示 |
| 警告 | `Brush.Warning` | `#FBBF24` | 回调时间、运维提示 |

**主色纪律**：除 `Primary` 外，不用大面积饱和绿/紫/红填充；成功态用 `#34D399` 小字即可。

---

## 2. 八磅空间网格（8-pt Grid）

基础单位 **8px**。外边距、内边距、控件最小高度为 8 的整数倍。

| px | 典型场景 |
|----|----------|
| 8 | 行内间距、徽章内边距 |
| 16 | 卡片内字段间距 |
| 24 | 页面左右边距、区块标题下间距 |
| 32 | 运营概览指标区与下方卡片 |
| 64 | 顶栏高度 |

**布局约定（与现 WPF 实现一致）**

- 顶栏高度 **64px**
- **左侧导航** 宽度 **224px**；项高 **40px**；激活态左侧 **2px** `Primary` 条 + 浅紫底
- 表格行高 ≥ **40px**；表头 `Brush.Card` + `MutedForeground`，**禁止**旧版深红表头
- 主操作每屏至多一个 `BtnPrimary`

---

## 3. 组件样式（WPF）

| 样式键 | 用途 |
|--------|------|
| `CardBorderStyle` | 指标卡、配置外框、成员表格外壳 |
| `BtnPrimary` / `BtnSecondary` / `BtnGhost` / `BtnDestructive` | 按钮层级 |
| `NavButtonStyle` / `NavButtonActiveStyle` | 左侧导航 |
| `InputTextBoxStyle` / `InputComboBoxStyle` | 表单输入 |
| `AdminDataGridStyle` | 成员列表 |
| `LogTerminalStyle` | 日志终端（等宽、深色卡片底） |

扩展令牌时：只改 `DarkLuxury.xaml`，并更新本文件 §1 表格。

---

## 4. 一句话原则

> **像 Linear / Vercel 一样安静**：背景几乎融于黑，结构靠 8pt 留白与 8% 白边框说话；颜色只为主操作和状态服务，其余一律灰阶。
