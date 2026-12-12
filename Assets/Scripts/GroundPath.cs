using UnityEngine;

public sealed class GroundPath : MonoBehaviour
{
    [System.Serializable]
    private struct Point
    {
        public Vector2 position;
        [Min(0f)] public float halfDepth;
    }

    [SerializeField] private Point[] points;

    public float StartX => points[0].position.x;
    public float EndX => points[points.Length - 1].position.x;

    // Retorna o centro do caminho na coordenada horizontal informada.
    public Vector2 CenterAt(float x) => Sample(x, out _);

    // Acompanha a inclinação do caminho e limita o deslocamento às bordas do trecho.
    public Vector2 Move(Vector2 current, Vector2 displacement)
    {
        float currentDepth = current.y - CenterAt(current.x).y;
        var center = Sample(current.x + displacement.x, out float halfDepth);
        center.y += Mathf.Clamp(currentDepth + displacement.y, -halfDepth, halfDepth);
        return center;
    }

    // Localiza o trecho que contém a coordenada e interpola seu centro e sua meia largura.
    private Vector2 Sample(float x, out float halfDepth)
    {
        x = Mathf.Clamp(x, StartX, EndX);
        for (int i = 1; i < points.Length; i++)
        {
            var end = points[i];
            if (x > end.position.x)
                continue;

            var start = points[i - 1];
            float t = Mathf.InverseLerp(start.position.x, end.position.x, x);
            halfDepth = Mathf.Lerp(start.halfDepth, end.halfDepth, t);
            return Vector2.Lerp(start.position, end.position, t);
        }

        halfDepth = 0f;
        return points[points.Length - 1].position;
    }

    // Desenha os limites do caminho no editor quando o objeto está selecionado.
    private void OnDrawGizmosSelected()
    {
        if (points == null)
            return;

        Gizmos.color = Color.green;
        for (int i = 1; i < points.Length; i++)
        {
            var start = points[i - 1];
            var end = points[i];
            var startDepth = Vector2.up * start.halfDepth;
            var endDepth = Vector2.up * end.halfDepth;
            Gizmos.DrawLine(start.position + startDepth, end.position + endDepth);
            Gizmos.DrawLine(start.position - startDepth, end.position - endDepth);
        }
    }
}
