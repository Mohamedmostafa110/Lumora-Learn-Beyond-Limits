using System.Text.Json;

namespace Lumora.Extensions
{
    public static class CartSessionExtensions
    {
        private const string CartSessionKey = "Lumora.CartIds";

        public static List<string> GetCartCourseIds(this ISession session)
        {
            var raw = session.GetString(CartSessionKey);
            if (string.IsNullOrWhiteSpace(raw))
                return new List<string>();

            try
            {
                return JsonSerializer.Deserialize<List<string>>(raw) ?? new List<string>();
            }
            catch
            {
                return new List<string>();
            }
        }

        public static (bool Added, int Count) AddCartCourseId(this ISession session, string courseId)
        {
            var ids = session.GetCartCourseIds();
            if (string.IsNullOrWhiteSpace(courseId))
                return (false, ids.Count);

            if (ids.Contains(courseId, StringComparer.Ordinal))
                return (false, ids.Count);

            ids.Add(courseId);
            SaveCartCourseIds(session, ids);
            return (true, ids.Count);
        }

        public static int RemoveCartCourseId(this ISession session, string courseId)
        {
            var ids = session.GetCartCourseIds();
            ids.RemoveAll(id => string.Equals(id, courseId, StringComparison.Ordinal));
            SaveCartCourseIds(session, ids);
            return ids.Count;
        }

        public static void ReplaceCartCourseIds(this ISession session, IEnumerable<string> courseIds)
        {
            var distinct = courseIds
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct(StringComparer.Ordinal)
                .ToList();
            SaveCartCourseIds(session, distinct);
        }

        public static void ClearCart(this ISession session)
        {
            session.Remove(CartSessionKey);
        }

        public static int GetCartCount(this ISession session) => session.GetCartCourseIds().Count;

        private static void SaveCartCourseIds(ISession session, List<string> ids)
        {
            if (ids.Count == 0)
            {
                session.Remove(CartSessionKey);
                return;
            }
            session.SetString(CartSessionKey, JsonSerializer.Serialize(ids));
        }
    }
}
