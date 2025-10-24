$(document).ready(function () {
    function loadNotifications() {
        $.get('/Dashboard/GetNotifications', function (response) {
            if (response.success && response.notifications.length > 0) {
                $('#notificationCount').text(response.notifications.length).show();

                let html = '';
                response.notifications.forEach(function (notification) {
                    const iconClass = notification.type === 'BookingConfirmed' ? 'fa-check-circle text-success' :
                        notification.type === 'BookingRejected' ? 'fa-times-circle text-danger' : 'fa-info-circle';

                    html += `
                        <div class="notification-item border-bottom pb-3 mb-3" data-id="${notification.id}">
                            <div class="d-flex align-items-start">
                                <i class="fas ${iconClass} fa-2x me-3 mt-1"></i>
                                <div class="flex-grow-1">
                                    <h6 class="mb-1">${notification.title}</h6>
                                    <p class="mb-1 small">${notification.message}</p>
                                    <small class="text-muted">${notification.createdAt}</small>
                                </div>
                                <button class="btn btn-sm btn-outline-secondary mark-read" data-id="${notification.id}">
                                    <i class="fas fa-check"></i>
                                </button>
                            </div>
                        </div>
                    `;
                });
                $('#notificationList').html(html);
            } else {
                $('#notificationCount').hide();
                $('#notificationList').html('<p class="text-center text-muted">No new notifications</p>');
            }
        });
    }

    $('#notificationBell').click(function (e) {
        e.preventDefault();
        loadNotifications();
        var modal = new bootstrap.Modal(document.getElementById('notificationModal'));
        modal.show();
    });

    $(document).on('click', '.mark-read', function () {
        const id = $(this).data('id');
        $.post('/Dashboard/MarkNotificationAsRead', { id: id }, function (response) {
            if (response.success) {
                $(`.notification-item[data-id="${id}"]`).fadeOut();
                const count = parseInt($('#notificationCount').text()) - 1;
                if (count > 0) {
                    $('#notificationCount').text(count);
                } else {
                    $('#notificationCount').hide();
                }
            }
        });
    });

    $('#markAllRead').click(function () {
        $.post('/Dashboard/MarkAllNotificationsAsRead', function (response) {
            if (response.success) {
                $('#notificationList').html('<p class="text-center text-muted">No new notifications</p>');
                $('#notificationCount').hide();
            }
        });
    });

    // Load notifications on page load
    loadNotifications();

    // Refresh notifications every 30 seconds
    setInterval(loadNotifications, 30000);
});