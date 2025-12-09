// ============================================
// 版权：Copyright (c) 2025 GB. All rights reserved.
// 文件名称：GameObjectBoundsExtensions.cs
// 作者：GB
// 创建时间：2024-05-23 19:35:26
// 修改时间：2025-12-07 21:49:42
// 版本：1.0.1
// 描述：GameObject边界计算和操作扩展方法
// Github：https://github.com/Gaobobo-C/GB.Extensions.git
// ============================================

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace GB.Extensions
{
    public static class GameObjectBoundsExtensions
    {
        /// <summary>
        /// 精确计算GameObject的边界（包括所有MeshFilter和SkinnedMeshRenderer）
        /// </summary>
        /// <param name="gameObject">目标GameObject</param>
        /// <returns>世界空间中的精确边界</returns>
        public static Bounds CalculatePreciseBounds(this GameObject gameObject)
        {
            bool hasBounds = false;
            Bounds bounds = new Bounds(gameObject.transform.position, Vector3.zero);

            // 处理所有MeshFilter
            MeshFilter[] meshFilters = gameObject.GetComponentsInChildren<MeshFilter>(true);
            foreach (MeshFilter meshFilter in meshFilters)
            {
                if (meshFilter.sharedMesh == null)
                    continue;

                Bounds meshBounds = CalculateMeshBounds(meshFilter.transform, meshFilter.sharedMesh);
                if (!hasBounds)
                {
                    bounds = meshBounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(meshBounds);
                }
            }

            // 处理所有SkinnedMeshRenderer
            SkinnedMeshRenderer[] skinnedRenderers = gameObject.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Mesh tempMesh = null;
            try
            {
                foreach (SkinnedMeshRenderer renderer in skinnedRenderers)
                {
                    if (renderer.sharedMesh == null)
                        continue;

                    // 创建临时Mesh用于烘焙（如果需要）
                    if (tempMesh == null)
                        tempMesh = new Mesh();

                    renderer.BakeMesh(tempMesh);
                    Bounds skinnedBounds = CalculateMeshBounds(renderer.transform, tempMesh);

                    if (!hasBounds)
                    {
                        bounds = skinnedBounds;
                        hasBounds = true;
                    }
                    else
                    {
                        bounds.Encapsulate(skinnedBounds);
                    }
                }
            }
            finally
            {
                // 确保清理临时Mesh
                if (tempMesh != null)
                {
                    Object.DestroyImmediate(tempMesh);
                }
            }

            return bounds;
        }

        /// <summary>
        /// 计算网格在世界空间中的边界
        /// </summary>
        /// <param name="transform">网格所在的Transform</param>
        /// <param name="mesh">网格数据</param>
        /// <returns>世界空间中的边界</returns>
        private static Bounds CalculateMeshBounds(Transform transform, Mesh mesh)
        {
            if (mesh == null || mesh.vertexCount == 0)
                return new Bounds(transform.position, Vector3.zero);

            Vector3[] vertices = mesh.vertices;
            Vector3 worldPosition = transform.TransformPoint(vertices[0]);
            Bounds bounds = new Bounds(worldPosition, Vector3.zero);

            for (int i = 1; i < vertices.Length; i++)
            {
                worldPosition = transform.TransformPoint(vertices[i]);
                bounds.Encapsulate(worldPosition);
            }

            return bounds;
        }

        /// <summary>
        /// 计算GameObject的边界（基于Renderer组件）
        /// </summary>
        /// <param name="gameObject">目标GameObject</param>
        /// <param name="localSpace">是否在局部空间计算（影响性能，不推荐运行时使用）</param>
        /// <returns>边界信息</returns>
        public static Bounds CalculateBounds(this GameObject gameObject, bool localSpace = false)
        {
            if (localSpace)
            {
                Debug.LogWarning("Local space bounds calculation modifies transform. Use cautiously.");
                return CalculateLocalBounds(gameObject);
            }

            return CalculateWorldBounds(gameObject);
        }

        /// <summary>
        /// 在局部空间计算边界（通过临时修改Transform）
        /// </summary>
        private static Bounds CalculateLocalBounds(GameObject gameObject)
        {
            Transform transform = gameObject.transform;
            Vector3 originalPosition = transform.position;
            Quaternion originalRotation = transform.rotation;
            Vector3 originalScale = transform.localScale;

            try
            {
                transform.position = Vector3.zero;
                transform.rotation = Quaternion.identity;
                transform.localScale = Vector3.one;

                return CalculateWorldBounds(gameObject);
            }
            finally
            {
                transform.position = originalPosition;
                transform.rotation = originalRotation;
                transform.localScale = originalScale;
            }
        }

        /// <summary>
        /// 在世界空间计算边界
        /// </summary>
        private static Bounds CalculateWorldBounds(GameObject gameObject)
        {
            Renderer[] renderers = gameObject.GetComponentsInChildren<Renderer>(true);

            if (renderers.Length == 0)
                return new Bounds(gameObject.transform.position, Vector3.zero);

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            return bounds;
        }

        /// <summary>
        /// 对齐GameObject的实际几何中心到指定位置
        /// </summary>
        /// <param name="gameObject">目标GameObject</param>
        /// <param name="targetPosition">目标世界空间位置</param>
        /// <param name="usePreciseBounds">是否使用精确边界计算（更准确但性能消耗更大）</param>
        public static void AlignBoundsCenter(this GameObject gameObject, Vector3 targetPosition, bool usePreciseBounds = true)
        {
            Bounds bounds = usePreciseBounds ?
                gameObject.CalculatePreciseBounds() :
                gameObject.CalculateBounds();

            if (bounds.size == Vector3.zero)
            {
                Debug.LogWarning("GameObject has no valid bounds. Cannot align center.");
                return;
            }

            Vector3 offset = bounds.center - gameObject.transform.position;
            gameObject.transform.position = targetPosition - offset;
        }

        /// <summary>
        /// 限制GameObject的边界尺寸到指定最大值
        /// </summary>
        /// <param name="gameObject">目标GameObject</param>
        /// <param name="maxSize">最大尺寸（世界空间单位）</param>
        /// <param name="preserveAspectRatio">是否保持宽高比</param>
        /// <param name="usePreciseBounds">是否使用精确边界计算</param>
        public static void LimitBoundsSize(this GameObject gameObject, Vector3 maxSize, bool preserveAspectRatio = true, bool usePreciseBounds = true)
        {
            Bounds bounds = usePreciseBounds ?
                gameObject.CalculatePreciseBounds() :
                gameObject.CalculateBounds();

            Vector3 currentSize = bounds.size;

            // 检查零尺寸
            if (currentSize.x <= 0 || currentSize.y <= 0 || currentSize.z <= 0)
            {
                Debug.LogWarning("GameObject has zero or negative size dimension. Cannot scale.");
                return;
            }

            // 计算缩放比例
            float scaleRatio;
            if (preserveAspectRatio)
            {
                // 保持宽高比，取最小的缩放比例
                scaleRatio = Mathf.Min(
                    maxSize.x / currentSize.x,
                    maxSize.y / currentSize.y,
                    maxSize.z / currentSize.z
                );

                // 确保缩放比例是有效的正数
                scaleRatio = Mathf.Max(scaleRatio, 0.001f);
            }
            else
            {
                // 为每个轴单独计算缩放比例
                Vector3 scaleFactors = new Vector3(
                    maxSize.x / currentSize.x,
                    maxSize.y / currentSize.y,
                    maxSize.z / currentSize.z
                );

                // 限制最小缩放值
                scaleFactors.x = Mathf.Max(scaleFactors.x, 0.001f);
                scaleFactors.y = Mathf.Max(scaleFactors.y, 0.001f);
                scaleFactors.z = Mathf.Max(scaleFactors.z, 0.001f);

                gameObject.transform.localScale = Vector3.Scale(gameObject.transform.localScale, scaleFactors);
                return;
            }

            // 应用统一缩放
            gameObject.transform.localScale *= scaleRatio;
        }

        /// <summary>
        /// 将GameObject适配到指定边界框内
        /// </summary>
        /// <param name="gameObject">目标GameObject</param>
        /// <param name="box">目标边界框</param>
        /// <param name="fitType">适配类型</param>
        /// <param name="usePreciseBounds">是否使用精确边界计算</param>
        public static void FitToBox(this GameObject gameObject, Transform box,
            BoundsFitType fitType = BoundsFitType.ContainWithAspectRatio, bool usePreciseBounds = true)
        {
            Bounds currentBounds = usePreciseBounds ?
                gameObject.CalculatePreciseBounds() :
                gameObject.CalculateBounds();

            Vector3 scaleFactors = Vector3.one;

            switch (fitType)
            {
                case BoundsFitType.Contain:
                    // 完全包含在目标边界内，可能会拉伸
                    scaleFactors = new Vector3(
                        box.localScale.x / currentBounds.size.x,
                        box.localScale.y / currentBounds.size.y,
                        box.localScale.z / currentBounds.size.z
                    );
                    break;

                case BoundsFitType.FitWidth:
                    // 适配宽度，保持宽高比
                    float widthRatio = box.localScale.x / currentBounds.size.x;
                    scaleFactors = new Vector3(widthRatio, widthRatio, widthRatio);
                    break;

                case BoundsFitType.FitHeight:
                    // 适配高度，保持宽高比
                    float heightRatio = box.localScale.y / currentBounds.size.y;
                    scaleFactors = new Vector3(heightRatio, heightRatio, heightRatio);
                    break;

                case BoundsFitType.ContainWithAspectRatio:
                    // 完全包含在目标边界内，保持宽高比
                    float minRatio = Mathf.Min(
                        box.localScale.x / currentBounds.size.x,
                        box.localScale.y / currentBounds.size.y,
                        box.localScale.z / currentBounds.size.z
                    );
                    scaleFactors = new Vector3(minRatio, minRatio, minRatio);
                    break;
            }

            // 确保缩放比例有效
            //scaleFactors.x = Mathf.Max(scaleFactors.x, 0.001f);
            //scaleFactors.y = Mathf.Max(scaleFactors.y, 0.001f);
            //scaleFactors.z = Mathf.Max(scaleFactors.z, 0.001f);

            // 应用缩放
            gameObject.transform.localScale = Vector3.Scale(gameObject.transform.localScale, scaleFactors);

            // 对齐到边界中心
            gameObject.AlignBoundsCenter(box.position, usePreciseBounds);
        }
    }

    /// <summary>
    /// 边界适配类型
    /// </summary>
    public enum BoundsFitType
    {
        /// <summary>
        /// 完全包含在目标边界内，保持宽高比（默认）
        /// </summary>
        ContainWithAspectRatio,

        /// <summary>
        /// 完全包含在目标边界内，不保持宽高比
        /// </summary>
        Contain,

        /// <summary>
        /// 适配宽度，保持宽高比
        /// </summary>
        FitWidth,

        /// <summary>
        /// 适配高度，保持宽高比
        /// </summary>
        FitHeight,
    }
}