const state = {
    users: [],
    courts: [],
    bookings: [],
    activeUserId: null,
    selectedDate: new Date().toISOString().split('T')[0],
    connection: null
};

const SLOTS = [];
for (let h = 6; h < 23; h++) {
    SLOTS.push(`${String(h).padStart(2, '0')}:00`);
    SLOTS.push(`${String(h).padStart(2, '0')}:30`);
}

document.addEventListener('DOMContentLoaded', async () => {
    const datePicker = document.getElementById('datePicker');
    datePicker.value = state.selectedDate;
    datePicker.addEventListener('change', async (e) => {
        state.selectedDate = e.target.value;
        await loadTimeline();
        await loadMatchmakingSuggestions();
    });

    document.getElementById('activeUserSelect').addEventListener('change', async (e) => {
        state.activeUserId = parseInt(e.target.value);
        await loadMatchmakingSuggestions();
    });

    document.getElementById('bookOpenMatchmaking').addEventListener('change', (e) => {
        document.getElementById('neededPlayersGroup').classList.toggle('d-none', !e.target.checked);
    });

    populateTimeSelects();
    await loadUsers();
    await loadTimeline();
    await loadMatchmakingSuggestions();
    await initSignalR();
});

function populateTimeSelects() {
    const startSel = document.getElementById('bookStartTime');
    const endSel = document.getElementById('bookEndTime');
    startSel.innerHTML = '';
    endSel.innerHTML = '';

    SLOTS.forEach(t => {
        startSel.innerHTML += `<option value="${t}:00">${t}</option>`;
    });
    for (let i = 1; i < SLOTS.length; i++) {
        endSel.innerHTML += `<option value="${SLOTS[i]}:00">${SLOTS[i]}</option>`;
    }
    endSel.innerHTML += `<option value="23:00:00">23:00</option>`;
}

async function apiFetch(url, options = {}) {
    const res = await fetch(url, {
        headers: { 'Content-Type': 'application/json' },
        ...options
    });
    const json = await res.json();
    if (!res.ok || !json.success) {
        throw new Error(json.message || 'Có lỗi xảy ra');
    }
    return json.data;
}

async function loadUsers() {
    state.users = await apiFetch('/api/users');
    const sel = document.getElementById('activeUserSelect');
    sel.innerHTML = state.users.map(u =>
        `<option value="${u.id}">${u.fullName} (Elo: ${u.eloRating} - ${u.skillLevelDisplay})</option>`
    ).join('');

    // Default to first Player (index 1) so user can test matchmaking immediately
    const defaultUser = state.users.find(u => u.role === 0) || state.users[0];
    if (defaultUser) {
        state.activeUserId = defaultUser.id;
        sel.value = defaultUser.id;
    }
}

async function loadTimeline() {
    const data = await apiFetch(`/api/bookings/timeline?date=${state.selectedDate}`);
    state.courts = data.courts;
    state.bookings = data.bookings;
    renderTimelineGrid();
}

function renderTimelineGrid() {
    const thead = document.getElementById('timelineHead');
    const tbody = document.getElementById('timelineBody');

    thead.innerHTML = `
        <tr>
            <th style="width:95px;">Khung giờ</th>
            ${state.courts.map(c => `
                <th>
                    <div>${c.name}</div>
                    <small class="fw-normal text-info">${formatVnd(c.basePricePerHour)}/h | Cao điểm: ${formatVnd(c.peakHourPrice)}/h</small>
                </th>
            `).join('')}
        </tr>
    `;

    // Track occupied cells for rowspan
    const skipCells = new Set();
    let html = '';

    for (let rowIdx = 0; rowIdx < SLOTS.length; rowIdx++) {
        const slotTime = SLOTS[rowIdx];
        const hour = parseInt(slotTime.split(':')[0]);
        const isPeak = hour >= 17 && hour < 21;

        html += `<tr>`;
        html += `<td class="time-col ${isPeak ? 'peak-hour' : ''}">${slotTime}</td>`;

        for (const court of state.courts) {
            const cellKey = `${court.id}_${rowIdx}`;
            if (skipCells.has(cellKey)) continue;

            const booking = findBookingStartingAt(court.id, slotTime);
            if (booking) {
                const span = calculateSlotSpan(booking.startTime, booking.endTime);
                for (let k = 1; k < span; k++) {
                    skipCells.add(`${court.id}_${rowIdx + k}`);
                }

                let cssClass = 'slot-booked';
                let badge = '<span class="badge bg-danger">Đã đặt</span>';
                if (booking.status === 2) {
                    cssClass = 'slot-completed';
                    badge = '<span class="badge bg-secondary">Hoàn thành</span>';
                } else if (booking.isOpenForMatchmaking && booking.neededPlayersCount > 0) {
                    cssClass = 'slot-matchmaking';
                    badge = `<span class="badge bg-warning text-dark">Tuyển +${booking.neededPlayersCount}</span>`;
                }

                html += `
                    <td rowspan="${span}" class="slot-cell ${cssClass}" onclick="openBookingDetail(${booking.id})">
                        <div class="d-flex flex-column align-items-center justify-content-center h-100 gap-1">
                            ${badge}
                            <div class="small">${booking.hostName}</div>
                            <div class="text-muted" style="font-size:0.75rem;">
                                ${booking.startTime.slice(0, 5)} - ${booking.endTime.slice(0, 5)} (${booking.participants.length} người)
                            </div>
                        </div>
                    </td>
                `;
            } else {
                const covered = findBookingCovering(court.id, slotTime);
                if (!covered) {
                    html += `
                        <td class="slot-cell slot-available" onclick="openNewBookingModal(${court.id}, '${slotTime}')">
                            <span class="small opacity-75"><i class="bi bi-plus"></i> Trống</span>
                        </td>
                    `;
                }
            }
        }
        html += `</tr>`;
    }

    tbody.innerHTML = html;
}

function findBookingStartingAt(courtId, slotTime) {
    return state.bookings.find(b => b.courtId === courtId && b.startTime.slice(0, 5) === slotTime);
}

function findBookingCovering(courtId, slotTime) {
    return state.bookings.find(b =>
        b.courtId === courtId &&
        b.startTime.slice(0, 5) <= slotTime &&
        b.endTime.slice(0, 5) > slotTime
    );
}

function calculateSlotSpan(startStr, endStr) {
    const [sh, sm] = startStr.split(':').map(Number);
    const [eh, em] = endStr.split(':').map(Number);
    return Math.max(1, ((eh * 60 + em) - (sh * 60 + sm)) / 30);
}

function openNewBookingModal(courtId = null, startTime = '17:00') {
    const courtSel = document.getElementById('bookCourtId');
    courtSel.innerHTML = state.courts.map(c => `<option value="${c.id}">${c.name}</option>`).join('');
    if (courtId) courtSel.value = courtId;

    document.getElementById('bookDate').value = state.selectedDate;
    document.getElementById('bookStartTime').value = `${startTime}:00`;

    // Default +1 hour
    const [h, m] = startTime.split(':').map(Number);
    const endH = Math.min(23, h + 1);
    const endStr = `${String(endH).padStart(2, '0')}:${endH === 23 ? '00' : String(m).padStart(2, '0')}:00`;
    document.getElementById('bookEndTime').value = endStr;

    document.getElementById('bookingErrorAlert').classList.add('d-none');
    new bootstrap.Modal(document.getElementById('bookingModal')).show();
}

async function submitBooking() {
    const errBox = document.getElementById('bookingErrorAlert');
    errBox.classList.add('d-none');

    const payload = {
        courtId: parseInt(document.getElementById('bookCourtId').value),
        userId: state.activeUserId,
        bookingDate: document.getElementById('bookDate').value,
        startTime: document.getElementById('bookStartTime').value,
        endTime: document.getElementById('bookEndTime').value,
        isOpenForMatchmaking: document.getElementById('bookOpenMatchmaking').checked,
        neededPlayersCount: document.getElementById('bookOpenMatchmaking').checked
            ? parseInt(document.getElementById('bookNeededPlayers').value)
            : 0
    };

    try {
        await apiFetch('/api/bookings', { method: 'POST', body: JSON.stringify(payload) });
        bootstrap.Modal.getInstance(document.getElementById('bookingModal')).hide();
    } catch (err) {
        errBox.textContent = err.message;
        errBox.classList.remove('d-none');
    }
}

async function loadMatchmakingSuggestions() {
    if (!state.activeUserId) return;
    const container = document.getElementById('matchmakingList');
    try {
        const list = await apiFetch(`/api/matchmaking/suggestions?userId=${state.activeUserId}`);
        if (!list.length) {
            container.innerHTML = `<div class="text-center text-muted py-4 small">Hiện chưa có kèo ghép trận mở nào phù hợp.</div>`;
            return;
        }

        container.innerHTML = list.map(s => `
            <div class="border rounded p-2 mb-2 bg-white shadow-sm">
                <div class="d-flex justify-content-between align-items-start mb-1">
                    <span class="fw-bold small text-dark">${s.courtName}</span>
                    ${s.isRecommended
                        ? `<span class="badge bg-success-subtle text-success border border-success">Phù hợp (&Delta;Elo ${s.eloDifference})</span>`
                        : `<span class="badge bg-secondary-subtle text-secondary">&Delta;Elo ${s.eloDifference}</span>`
                    }
                </div>
                <div class="small text-muted mb-1">
                    <i class="bi bi-clock me-1"></i>${s.bookingDate} | ${s.startTime.slice(0, 5)} - ${s.endTime.slice(0, 5)}
                </div>
                <div class="small mb-2">
                    Chủ kèo: <strong>${s.hostName}</strong> &bull; Elo TB: <strong>${s.averageMatchElo}</strong><br/>
                    Cần thêm: <strong class="text-warning-emphasis">${s.neededPlayersCount} người</strong> &bull; Dự kiến ~${formatVnd(s.EstimatedPricePerPlayer ?? s.estimatedPricePerPlayer)}/người
                </div>
                <div class="d-flex gap-1">
                    <button class="btn btn-warning btn-sm flex-grow-1 fw-semibold" onclick="joinMatch(${s.bookingId})">
                        <i class="bi bi-person-plus-fill me-1"></i>Vào kèo ngay
                    </button>
                    <button class="btn btn-outline-secondary btn-sm" onclick="openBookingDetail(${s.bookingId})">
                        Chi tiết
                    </button>
                </div>
            </div>
        `).join('');
    } catch (err) {
        container.innerHTML = `<div class="text-danger small">${err.message}</div>`;
    }
}

async function openBookingDetail(bookingId) {
    const b = await apiFetch(`/api/bookings/${bookingId}`);
    document.getElementById('detailModalTitle').textContent =
        `${b.courtName} (${b.startTime.slice(0, 5)} - ${b.endTime.slice(0, 5)})`;

    const alreadyJoined = b.participants.some(p => p.userId === state.activeUserId);

    document.getElementById('detailModalBody').innerHTML = `
        <div class="row g-2 mb-3">
            <div class="col-md-6"><strong>Chủ sân/đặt:</strong> ${b.hostName} (Elo: ${b.hostElo})</div>
            <div class="col-md-6"><strong>Tiền sân:</strong> <span class="text-success fw-bold">${formatVnd(b.totalCourtPrice)}</span></div>
            <div class="col-md-6"><strong>Trạng thái:</strong> <span class="badge bg-info text-dark">${b.statusDisplay}</span></div>
            <div class="col-md-6"><strong>Ghép trận:</strong> ${b.isOpenForMatchmaking ? `Đang tuyển +${b.neededPlayersCount} người` : 'Đã đóng'}</div>
        </div>
        <h6 class="fw-bold">Danh sách người chơi (${b.participants.length}):</h6>
        <div class="list-group mb-2">
            ${b.participants.map(p => `
                <div class="list-group-item d-flex justify-content-between align-items-center">
                    <div>
                        <span class="badge ${p.team === 0 ? 'bg-primary' : 'bg-danger'} me-2">${p.teamDisplay}</span>
                        <strong>${p.fullName}</strong>
                        <span class="text-muted small ms-2">(${p.skillLevelDisplay})</span>
                    </div>
                    <span class="badge bg-dark">Elo ${p.eloRating}</span>
                </div>
            `).join('')}
        </div>
    `;

    let footerHtml = `<button type="button" class="btn btn-secondary" data-bs-dismiss="modal">Đóng</button>`;

    if (b.status !== 2 && b.status !== 3) {
        if (b.isOpenForMatchmaking && b.neededPlayersCount > 0 && !alreadyJoined) {
            footerHtml += `
                <button class="btn btn-primary" onclick="joinMatch(${b.id}, 0, true)">Vào Đội A</button>
                <button class="btn btn-danger" onclick="joinMatch(${b.id}, 1, true)">Vào Đội B</button>
            `;
        }
        footerHtml += `
            <button class="btn btn-outline-danger" onclick="cancelBooking(${b.id})">Hủy lịch</button>
            <button class="btn btn-success" onclick="openBillingModal(${b.id})">
                <i class="bi bi-qr-code me-1"></i>Kết thúc trận &amp; Chia tiền
            </button>
        `;
    } else if (b.status === 2) {
        footerHtml += `
            <button class="btn btn-primary" onclick="viewExistingBill(${b.id})">
                <i class="bi bi-receipt me-1"></i>Xem hóa đơn VietQR
            </button>
        `;
    }

    document.getElementById('detailModalFooter').innerHTML = footerHtml;
    new bootstrap.Modal(document.getElementById('detailModal')).show();
}

async function joinMatch(bookingId, preferredTeam = null, closeDetailModal = false) {
    try {
        await apiFetch(`/api/matchmaking/${bookingId}/join`, {
            method: 'POST',
            body: JSON.stringify({ userId: state.activeUserId, preferredTeam })
        });
        if (closeDetailModal) {
            bootstrap.Modal.getInstance(document.getElementById('detailModal'))?.hide();
        }
    } catch (err) {
        showToast(err.message, 'danger');
    }
}

async function cancelBooking(bookingId) {
    try {
        await apiFetch(`/api/bookings/${bookingId}/cancel?userId=${state.activeUserId}`, { method: 'POST' });
        bootstrap.Modal.getInstance(document.getElementById('detailModal'))?.hide();
    } catch (err) {
        showToast(err.message, 'danger');
    }
}

function openBillingModal(bookingId) {
    bootstrap.Modal.getInstance(document.getElementById('detailModal'))?.hide();
    document.getElementById('billingBookingId').value = bookingId;
    document.getElementById('billingInputSection').classList.remove('d-none');
    document.getElementById('billingResultSection').classList.add('d-none');
    new bootstrap.Modal(document.getElementById('billingModal')).show();
}

async function viewExistingBill(bookingId) {
    bootstrap.Modal.getInstance(document.getElementById('detailModal'))?.hide();
    document.getElementById('billingBookingId').value = bookingId;
    document.getElementById('billingInputSection').classList.add('d-none');
    const summary = await apiFetch(`/api/billing/${bookingId}`);
    renderBillingResult(summary);
    new bootstrap.Modal(document.getElementById('billingModal')).show();
}

async function submitCompleteAndBill() {
    const bookingId = parseInt(document.getElementById('billingBookingId').value);
    const winVal = document.getElementById('billingWinningTeam').value;
    const payload = {
        winningTeam: winVal === '' ? null : parseInt(winVal),
        shuttlecockUsedCount: parseInt(document.getElementById('billingShuttleCount').value) || 0,
        shuttlecockUnitPrice: parseFloat(document.getElementById('billingShuttlePrice').value) || 25000
    };

    try {
        const summary = await apiFetch(`/api/billing/${bookingId}/complete`, {
            method: 'POST',
            body: JSON.stringify(payload)
        });
        renderBillingResult(summary);
        await loadUsers(); // Refresh Elo in top selector
    } catch (err) {
        showToast(err.message, 'danger');
    }
}

function renderBillingResult(summary) {
    const resultDiv = document.getElementById('billingResultSection');
    resultDiv.classList.remove('d-none');

    const eloHtml = summary.eloChanges && summary.eloChanges.length ? `
        <div class="alert alert-info py-2">
            <strong><i class="bi bi-graph-up-arrow me-1"></i>Cập nhật Elo sau trận:</strong>
            <div class="d-flex flex-wrap gap-2 mt-1">
                ${summary.eloChanges.map(e => `
                    <span class="badge bg-white text-dark border">
                        ${e.fullName}: ${e.oldElo} &rarr; <strong>${e.newElo}</strong>
                        <span class="${e.eloDelta >= 0 ? 'text-success' : 'text-danger'}">(${e.eloDelta >= 0 ? '+' : ''}${e.eloDelta})</span>
                    </span>
                `).join('')}
            </div>
        </div>
    ` : '';

    resultDiv.innerHTML = `
        <div class="alert alert-success d-flex justify-content-between align-items-center">
            <div>
                <strong>${summary.courtName}</strong> (${summary.startTime.slice(0, 5)} - ${summary.endTime.slice(0, 5)})<br/>
                Tiền sân: ${formatVnd(summary.totalCourtPrice)} + Tiền cầu (${summary.shuttlecockUsedCount} quả): ${formatVnd(summary.totalShuttlecockPrice)}
            </div>
            <div class="fs-5 fw-bold">Tổng cộng: ${formatVnd(summary.grandTotal)}</div>
        </div>
        ${eloHtml}
        <div class="row g-3">
            ${summary.participantBills.map(bill => `
                <div class="col-md-6 col-lg-3">
                    <div class="card h-100 text-center border ${bill.isPaid ? 'border-success bg-success-subtle' : ''}">
                        <div class="card-body">
                            <span class="badge bg-dark mb-1">${bill.teamDisplay}</span>
                            <h6 class="fw-bold mb-1">${bill.fullName}</h6>
                            <div class="fs-5 fw-bold text-primary mb-2">${formatVnd(bill.amountToPay)}</div>
                            <img src="${bill.vietQrUrl}" alt="VietQR" class="vietqr-img img-fluid mb-2" />
                            <button class="btn btn-sm w-100 ${bill.isPaid ? 'btn-success' : 'btn-outline-success'}"
                                onclick="togglePaid(${summary.bookingId}, ${bill.participantId}, ${!bill.isPaid})">
                                <i class="bi ${bill.isPaid ? 'bi-check-circle-fill' : 'bi-circle'} me-1"></i>
                                ${bill.isPaid ? 'Đã thanh toán' : 'Đánh dấu đã trả'}
                            </button>
                        </div>
                    </div>
                </div>
            `).join('')}
        </div>
    `;
}

async function togglePaid(bookingId, participantId, isPaid) {
    await apiFetch(`/api/billing/${bookingId}/participants/${participantId}/paid`, {
        method: 'PATCH',
        body: JSON.stringify({ isPaid })
    });
    const summary = await apiFetch(`/api/billing/${bookingId}`);
    renderBillingResult(summary);
}

async function initSignalR() {
    const badge = document.getElementById('signalrStatus');
    state.connection = new signalR.HubConnectionBuilder()
        .withUrl('/hubs/court')
        .withAutomaticReconnect()
        .build();

    state.connection.on('ScheduleUpdated', async (payload) => {
        showToast(payload.message, 'success');
        if (payload.date === state.selectedDate) {
            await loadTimeline();
        }
        await loadMatchmakingSuggestions();
    });

    try {
        await state.connection.start();
        badge.className = 'badge bg-success d-flex align-items-center gap-1 py-2 px-3';
        badge.innerHTML = '<span class="status-dot bg-white"></span> Real-time Đã kết nối';
    } catch (err) {
        badge.className = 'badge bg-danger d-flex align-items-center gap-1 py-2 px-3';
        badge.innerHTML = '<span class="status-dot bg-white"></span> Mất kết nối Real-time';
    }
}

function showToast(message, type = 'success') {
    const container = document.getElementById('toastContainer');
    const toastEl = document.createElement('div');
    toastEl.className = `toast align-items-center text-bg-${type} border-0`;
    toastEl.setAttribute('role', 'alert');
    toastEl.innerHTML = `
        <div class="d-flex">
            <div class="toast-body">${message}</div>
            <button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast"></button>
        </div>
    `;
    container.appendChild(toastEl);
    const toast = new bootstrap.Toast(toastEl, { delay: 4000 });
    toast.show();
    toastEl.addEventListener('hidden.bs.toast', () => toastEl.remove());
}

function formatVnd(amount) {
    return new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' }).format(amount || 0);
}
