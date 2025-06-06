namespace RF_2A_WeldingReports.Models
{
    /// <summary>
    /// Класс, представляющий собой модель данных о пользователе из конфигурации.
    /// </summary>
    public class User
    {
        /// <summary>
        /// Идентификатор пользователя.
        /// </summary>
        public string Id { get; set; }

        /// <summary>
        /// Роль пользователя.
        /// </summary>
        public Role Role { get; set; }

        /// <summary>
        /// Имя пользователя. Используется для удобства администрирования списка ролей.
        /// </summary>
        public string Name { get; set; }
    }

    /// <summary>
    /// Роль пользователя.
    /// </summary>
    public enum Role
    {
        /// <summary>
        /// Без доступа.
        /// </summary>
        None = 0,

        /// <summary>
        /// Доступ на просмотр.
        /// </summary>
        Viewer = 1,

        /// <summary>
        /// Доступ на редактирование.
        /// </summary>
        Editor = 2,

        /// <summary>
        /// Доступ на редактирование любых данных.
        /// </summary>
        IT = 3
    }
}