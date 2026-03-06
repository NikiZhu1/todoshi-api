namespace DataAccess.Models
{
    public class ToDo
    {
        public int Id { get; set; }

        /// <summary>
        /// Id пользователя владельца
        /// </summary>
        public int UserId { get; set; }

        /// <summary>
        /// Id временного плана
        /// </summary>
        public int TimePlanId { get; set; }

        /// <summary>
        /// Название
        /// </summary>
        public string Title { get; set; }

        /// <summary>
        /// Заметки
        /// </summary>
        public string Notes { get; set; }

        /// <summary>
        /// Длительность
        /// </summary>
        public int EstimatedDurationMinutes { get; set; }

        /// <summary>
        /// Дата начала задачи
        /// </summary>
        public DateTime EarliestStart { get; set; }

        /// <summary>
        /// Дата конца задачи
        /// </summary>
        public DateTime? Deadline { get; set; }

        /// <summary>
        /// Может ли задача разделяться
        /// </summary>
        public bool IsSplittable { get; set; }

        /// <summary>
        /// Закреплена ли задача (время задача закреплено и при планировании не переносится)
        /// </summary>
        public bool IsPinned { get; set; }

        /// <summary>
        /// Статус задачи: 0 - незапланировано, 1 - запланировано, 2 - выполнено
        /// </summary>
        public int Status { get; set; }

        /// <summary>
        /// Приоритет задачи: 0 - высокий , 1 - средний, 2 - низкий
        /// </summary>
        public ToDoPriority Priority { get; set; }

        /// <summary>
        /// Цвет задачи
        /// </summary>
        public string Color { get; set; }

        /// <summary>
        /// Дата создания задачи
        /// </summary>
        public DateTime Created { get; set; }
    }
}
