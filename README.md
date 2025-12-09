# GameObjectBoundsExtensions
Unity常用扩展方法；

一：GameObjectBoundsExtensions（GameObject边界计算和操作扩展）

功能特点
精确边界计算：支持MeshFilter和SkinnedMeshRenderer的边界计算；
边界对齐：无视模型偏移，将物体实际几何中心对齐到指定位置；
尺寸限制：限制物体实际尺寸到指定大小，支持保持宽高比；
边界适配：将物体适配到边界框内，提供多种适配模式；


主要方法
CalculatePreciseBounds() - 精确计算物体边界；
CalculateBounds() - 快速计算物体边界；
AlignBoundsCenter() - 对齐物体实际几何中心；
LimitBoundsSize() - 限制物体最大尺寸；
FitToBox() - 将物体适配到边界框内；


适配类型
ContainWithAspectRatio - 保持宽高比，完全适配到边界框内（默认）；
Contain - 拉伸填充边界框，不保持宽高比；
FitWidth - 适配宽度，保持宽高比；
FitHeight - 适配高度，保持宽高比；


使用示例
// 计算边界
Bounds bounds = obj.CalculatePreciseBounds();
// 对齐中心
obj.AlignBoundsCenter(Vector3.zero);
// 限制尺寸
obj.LimitBoundsSize(new Vector3(2, 2, 2));
// 适配到边界框
obj.FitToBox(targetBox, BoundsFitType.ContainWithAspectRatio);

![截图](screenshot.jpg)


版本
当前版本：V1.0.1