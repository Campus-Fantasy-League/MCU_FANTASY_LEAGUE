(() => {
    const form = document.getElementById('squad-form');
    if (!form) return;
    const cards = [...form.querySelectorAll('.player-option')];
    const byId = new Map(cards.map(card => [card.dataset.playerId, card]));
    const captain = document.getElementById('captain-id');
    const vice = document.getElementById('vice-id');
    const name = document.getElementById('TeamName');
    const guidance = document.getElementById('squad-guidance');
    const save = document.getElementById('save-squad');
    const undoButton = document.getElementById('undo-lineup');
    const positions = ['Forward', 'Midfielder', 'Defender', 'Goalkeeper'];
    const budget = Number(form.dataset.budget);
    const size = Number(form.dataset.size);
    const maxTeam = Number(form.dataset.maxTeam);
    const original = new Set(form.dataset.original.split(',').filter(Boolean));
    const freeTransfers = form.dataset.freeTransfers ? Number(form.dataset.freeTransfers) : null;
    const transfersUsed = Number(form.dataset.transfersUsed);
    const starters = new Set(form.dataset.starters.split(',').filter(Boolean));
    let bench = form.dataset.bench.split(',').filter(Boolean);
    const starterTarget = { Goalkeeper: 1, Defender: 3, Midfielder: 4, Forward: 3 };
    const starterMaximum = { Goalkeeper: 1, Defender: 5, Midfielder: 5, Forward: 3 };
    let dragId = null;
    const history = [];
    let lastState = null;

    const selected = () => cards.filter(card => card.querySelector('input').checked);
    const el = (tag, className, value) => {
        const item = document.createElement(tag);
        item.className = className;
        if (value !== undefined) item.textContent = value;
        return item;
    };
    const positionOf = id => byId.get(id)?.dataset.position;
    const validFormation = () => {
        const count = position => [...starters].filter(id => positionOf(id) === position).length;
        return starters.size === 11 && count('Goalkeeper') === 1 && count('Defender') >= 3 &&
            count('Midfielder') >= 2 && count('Forward') >= 1;
    };
    const snapshot = () => ({
        selected: selected().map(card => card.dataset.playerId),
        starters: [...starters], bench: [...bench],
        captain: captain.value, vice: vice.value
    });
    function recordUndo() {
        if (!lastState) return;
        history.push(lastState);
        if (history.length > 20) history.shift();
        undoButton.disabled = false;
    }

    function placeSelected(id) {
        const position = positionOf(id);
        const atPosition = [...starters].filter(value => positionOf(value) === position).length;
        if (starters.size < 11 && atPosition < starterTarget[position]) starters.add(id);
        else bench.push(id);
    }

    function clearCaptainIfBenched(id) {
        if (captain.value === id) captain.value = '0';
        if (vice.value === id) vice.value = '0';
    }

    function moveToBench(id) {
        starters.delete(id);
        clearCaptainIfBenched(id);
        if (!bench.includes(id)) bench.push(id);
    }

    function moveToPitch(id, position, replaceId = null) {
        if (positionOf(id) !== position) return false;
        if (replaceId && positionOf(replaceId) !== position) return false;
        if (starters.has(id)) {
            if (!replaceId) return false;
            const order = [...starters];
            const from = order.indexOf(id);
            const to = order.indexOf(replaceId);
            [order[from], order[to]] = [order[to], order[from]];
            starters.clear();
            order.forEach(value => starters.add(value));
            update();
            return true;
        }
        if (!replaceId && (starters.size >= 11 ||
            [...starters].filter(value => positionOf(value) === position).length >= starterMaximum[position])) return false;
        if (replaceId) moveToBench(replaceId);
        bench = bench.filter(value => value !== id);
        starters.add(id);
        update();
        return true;
    }

    function dropPlayer(id, target) {
        const card = byId.get(id);
        if (!card) return;
        const picked = card.querySelector('input').checked;
        if (!picked && selected().length >= size) {
            guidance.textContent = 'Remove a player before adding another.';
            return;
        }
        const targetPlayer = target.closest('.pitch-player');
        const targetId = targetPlayer?.dataset.playerId;
        const pitch = target.closest('[data-pitch-position]');
        const benchSlot = target.closest('.bench-slot');
        if (pitch) {
            const position = pitch.dataset.pitchPosition;
            if (targetId === id) return;
            if (targetId && !starters.has(targetId)) return;
            if (!targetId && starters.has(id)) return;
            if (positionOf(id) !== position ||
                (targetId && positionOf(targetId) !== position) ||
                (!targetId && starters.size >= 11)) {
                guidance.textContent = `Only a ${position.toLowerCase()} can play in this row. Swap with a player when the XI is full.`;
                return;
            }
            recordUndo();
            if (!picked) card.querySelector('input').checked = true;
            if (!moveToPitch(id, position, targetId)) {
                if (!picked) card.querySelector('input').checked = false;
                guidance.textContent = `Only a ${position.toLowerCase()} can play in this row. Swap with a player when the XI is full.`;
            }
        } else if (benchSlot) {
            if (!picked || targetId === id) return;
            const sourceIsKeeper = positionOf(id) === 'Goalkeeper';
            const targetIsKeeper = positionOf(targetId) === 'Goalkeeper';
            if (sourceIsKeeper !== targetIsKeeper) {
                guidance.textContent = 'Goalkeepers can only use the goalkeeper bench slot.';
                return;
            }
            recordUndo();
            if (starters.has(id)) {
                moveToBench(id);
                bench = bench.filter(value => value !== targetId);
                starters.add(targetId);
            } else {
                bench = bench.filter(value => value !== id);
                bench.splice(bench.indexOf(targetId), 0, id);
            }
            update();
        } else if (target.closest('.bench-panel') && picked && starters.has(id) && bench.length < 4) {
            recordUndo();
            moveToBench(id);
            update();
        }
    }

    function renderPlayer(card, isStarter) {
        const id = card.dataset.playerId;
        const item = el('div', 'pitch-player');
        item.dataset.playerId = id;
        item.draggable = true;
        item.title = 'Drag to a matching pitch row or a substitute slot';
        const badge = card.dataset.teamLogo
            ? el('img', 'pitch-player-logo')
            : el('span', 'pitch-player-badge', card.dataset.teamShort || 'FC');
        if (card.dataset.teamLogo) {
            badge.src = card.dataset.teamLogo;
            badge.alt = '';
        } else {
            badge.style.setProperty('--team-color', card.dataset.teamColor || '#28c7be');
        }
        item.append(badge, el('span', 'pitch-player-name', card.dataset.playerName),
            el('span', 'pitch-player-price', `${Number(card.dataset.price).toFixed(1)} cr`));
        const actions = el('span', 'pitch-player-actions');
        if (isStarter) {
            for (const [label, input, other] of [['C', captain, vice], ['V', vice, captain]]) {
                const button = el('button', 'captain-choice', label);
                button.type = 'button';
                button.title = `${label === 'C' ? 'Captain' : 'Vice-captain'}: ${card.dataset.playerName}`;
                button.setAttribute('aria-label', `Set ${card.dataset.playerName} as ${label === 'C' ? 'captain' : 'vice-captain'}`);
                button.setAttribute('aria-pressed', String(input.value === id));
                if (input.value === id) button.classList.add('is-active');
                button.addEventListener('click', () => {
                    recordUndo();
                    input.value = id;
                    if (other.value === id) other.value = '0';
                    update();
                });
                actions.append(button);
            }
        }
        const toggle = el('button', 'lineup-toggle', isStarter ? 'Bench' : 'Start');
        toggle.type = 'button';
        toggle.setAttribute('aria-label', `${isStarter ? 'Bench' : 'Start'} ${card.dataset.playerName}`);
        toggle.addEventListener('click', () => {
            if (isStarter) {
                recordUndo();
                moveToBench(id);
            } else if (starters.size < 11) {
                recordUndo();
                if (!moveToPitch(id, card.dataset.position))
                    guidance.textContent = 'That position is full in the starting XI. Swap with a starter instead.';
                return;
            }
            update();
        });
        actions.append(toggle);
        if (!isStarter && card.dataset.position !== 'Goalkeeper') {
            for (const [label, shift] of [['↑', -1], ['↓', 1]]) {
                const button = el('button', 'bench-order', label);
                button.type = 'button';
                button.setAttribute('aria-label', `Move ${card.dataset.playerName} ${shift < 0 ? 'up' : 'down'} the substitute order`);
                button.addEventListener('click', () => {
                    const outfield = bench.filter(value => positionOf(value) !== 'Goalkeeper');
                    const index = outfield.indexOf(id);
                    const next = index + shift;
                    if (next >= 0 && next < outfield.length) {
                        recordUndo();
                        [outfield[index], outfield[next]] = [outfield[next], outfield[index]];
                        bench = bench.filter(value => positionOf(value) === 'Goalkeeper').concat(outfield);
                        update();
                    }
                });
                actions.append(button);
            }
        }
        const remove = el('button', 'remove-pick', '×');
        remove.type = 'button';
        remove.setAttribute('aria-label', `Remove ${card.dataset.playerName}`);
        remove.addEventListener('click', () => {
            recordUndo();
            card.querySelector('input').checked = false;
            update();
        });
        actions.append(remove);
        item.append(actions);
        return item;
    }

    function update() {
        const picked = selected();
        const ids = new Set(picked.map(card => card.dataset.playerId));
        for (const id of starters) if (!ids.has(id)) starters.delete(id);
        bench = bench.filter(id => ids.has(id) && !starters.has(id));
        if (picked.length === size && starters.size === 0) {
            bench = [];
            for (const card of picked) placeSelected(card.dataset.playerId);
        }
        for (const card of picked) {
            const id = card.dataset.playerId;
            if (!starters.has(id) && !bench.includes(id)) placeSelected(id);
        }
        bench = bench.filter((id, index) => bench.indexOf(id) === index)
            .sort((a, b) => (positionOf(a) === 'Goalkeeper' ? 0 : 1) - (positionOf(b) === 'Goalkeeper' ? 0 : 1));
        if (!starters.has(captain.value)) captain.value = '0';
        if (!starters.has(vice.value)) vice.value = '0';

        const inputs = document.getElementById('lineup-inputs');
        inputs.replaceChildren();
        for (const [field, values] of [['StartingIds', [...starters]], ['BenchIds', bench]]) {
            for (const id of values) {
                const input = document.createElement('input');
                input.type = 'hidden'; input.name = field; input.value = id;
                inputs.append(input);
            }
        }
        const spent = picked.reduce((sum, card) => sum + Number(card.dataset.price), 0);
        const left = budget - spent;
        document.getElementById('count').textContent = picked.length;
        document.getElementById('starter-count').textContent = starters.size;
        document.getElementById('spent').textContent = spent.toFixed(1);
        const transferPreview = document.getElementById('transfer-preview');
        if (transferPreview && freeTransfers !== null) {
            const incoming = picked.filter(card => !original.has(card.dataset.playerId)).length;
            const total = transfersUsed + incoming;
            transferPreview.textContent = `${total} used, ${Math.max(0, total - freeTransfers) * 4} point hit`;
        }
        const leftElement = document.getElementById('left');
        leftElement.textContent = left.toFixed(1);
        leftElement.classList.toggle('is-over', left < 0);
        for (const card of cards) card.classList.toggle('is-selected', ids.has(card.dataset.playerId));

        const errors = [];
        if (picked.length !== size) errors.push(`Pick ${size} players (${picked.length} selected).`);
        for (const position of positions) {
            const total = picked.filter(card => card.dataset.position === position).length;
            const limit = Number(form.dataset[`limit${position}`]);
            if (total !== limit) errors.push(`${position}: ${total} of ${limit} selected.`);
            const group = picked.filter(card => starters.has(card.dataset.playerId) && card.dataset.position === position);
            document.getElementById(`c-${position}`).textContent = group.length;
            const line = form.querySelector(`[data-pitch-position="${position}"]`);
            line.replaceChildren(...group.map(card => renderPlayer(card, true)));
            for (let empty = group.length; empty < starterTarget[position]; empty++)
                line.append(el('div', 'pitch-empty-slot', '+'));
        }
        const benchArea = document.getElementById('bench-players');
        benchArea.replaceChildren(...bench.map((id, index) => {
            const slot = el('div', 'bench-slot');
            slot.append(el('span', 'bench-number', positionOf(id) === 'Goalkeeper' ? 'GK' : String(index)), renderPlayer(byId.get(id), false));
            return slot;
        }));
        if (left < 0) errors.push(`Your squad is ${Math.abs(left).toFixed(1)} credits over budget.`);
        const teamCounts = new Map();
        for (const card of picked) teamCounts.set(card.dataset.teamId, (teamCounts.get(card.dataset.teamId) || 0) + 1);
        if ([...teamCounts.values()].some(count => count > maxTeam)) errors.push(`Choose no more than ${maxTeam} players from one team.`);
        if (picked.some(card => card.dataset.active !== 'true')) errors.push('Remove unavailable players.');
        if (!validFormation()) errors.push('Set 11 starters: 1 GK, at least 3 DEF, 2 MID and 1 FWD.');
        if (bench.length !== 4 || positionOf(bench[0]) !== 'Goalkeeper' || bench.slice(1).some(id => positionOf(id) === 'Goalkeeper'))
            errors.push('Set one goalkeeper and three outfield substitutes.');
        if (captain.value === '0') errors.push('Choose a starting captain.');
        if (vice.value === '0') errors.push('Choose a starting vice-captain.');
        if (!name.value.trim()) errors.push('Name your fantasy team.');
        save.disabled = errors.length > 0;
        guidance.textContent = errors.length ? errors[0] : 'Your lineup is ready. Save it before the deadline.';
        guidance.classList.toggle('is-ready', errors.length === 0);
        lastState = snapshot();
        undoButton.disabled = history.length === 0;
    }

    function filter() {
        const query = document.getElementById('player-search').value.trim().toLocaleLowerCase();
        const position = document.getElementById('position-filter').value;
        const team = document.getElementById('team-filter').value;
        let visible = 0;
        for (const card of cards) {
            const show = (!query || card.dataset.search.toLocaleLowerCase().includes(query)) &&
                (!position || card.dataset.position === position) && (!team || card.dataset.teamId === team);
            card.hidden = !show;
            if (show) visible++;
        }
        document.getElementById('visible-count').textContent = visible;
    }
    const dragSource = event => event.target.closest('.pitch-player, .player-option');
    form.addEventListener('dragstart', event => {
        const source = dragSource(event);
        if (!source || event.target.closest('button, input')) return;
        dragId = source.dataset.playerId;
        event.dataTransfer.effectAllowed = 'move';
        event.dataTransfer.setData('text/plain', dragId);
        source.classList.add('is-dragging');
    });
    form.addEventListener('dragover', event => {
        if (!dragId) return;
        const target = event.target.closest('[data-pitch-position], .bench-slot, .bench-panel');
        form.querySelectorAll('.is-drop-target').forEach(item => item.classList.remove('is-drop-target'));
        if (!target) return;
        event.preventDefault();
        target.classList.add('is-drop-target');
    });
    form.addEventListener('drop', event => {
        if (!dragId) return;
        event.preventDefault();
        dropPlayer(dragId, event.target);
        dragId = null;
        form.querySelectorAll('.is-drop-target, .is-dragging').forEach(item =>
            item.classList.remove('is-drop-target', 'is-dragging'));
    });
    form.addEventListener('dragend', () => {
        dragId = null;
        form.querySelectorAll('.is-drop-target, .is-dragging').forEach(item =>
            item.classList.remove('is-drop-target', 'is-dragging'));
    });

    let touchDrag = null;
    form.addEventListener('pointerdown', event => {
        if (event.pointerType === 'mouse' || event.target.closest('button, input')) return;
        const source = event.target.closest('.pitch-player');
        if (!source) return;
        touchDrag = { id: source.dataset.playerId, x: event.clientX, y: event.clientY, source, ghost: null };
    });
    form.addEventListener('pointermove', event => {
        if (!touchDrag) return;
        const moved = Math.hypot(event.clientX - touchDrag.x, event.clientY - touchDrag.y);
        if (!touchDrag.ghost && moved < 10) return;
        if (!touchDrag.ghost) {
            touchDrag.ghost = el('div', 'squad-drag-ghost', byId.get(touchDrag.id)?.dataset.playerName || 'Player');
            document.body.append(touchDrag.ghost);
            touchDrag.source.classList.add('is-dragging');
        }
        event.preventDefault();
        touchDrag.ghost.style.left = `${event.clientX + 12}px`;
        touchDrag.ghost.style.top = `${event.clientY + 12}px`;
        form.querySelectorAll('.is-drop-target').forEach(item => item.classList.remove('is-drop-target'));
        document.elementFromPoint(event.clientX, event.clientY)
            ?.closest('[data-pitch-position], .bench-slot, .bench-panel')?.classList.add('is-drop-target');
    });
    const finishTouchDrag = event => {
        if (!touchDrag) return;
        if (touchDrag.ghost) {
            const target = document.elementFromPoint(event.clientX, event.clientY);
            if (target && event.type !== 'pointercancel') dropPlayer(touchDrag.id, target);
            touchDrag.ghost.remove();
            touchDrag.source.classList.remove('is-dragging');
            form.querySelectorAll('.is-drop-target').forEach(item => item.classList.remove('is-drop-target'));
        }
        touchDrag = null;
    };
    form.addEventListener('pointerup', finishTouchDrag);
    form.addEventListener('pointercancel', finishTouchDrag);
    for (const card of cards) {
        card.draggable = true;
        card.querySelector('input').addEventListener('change', () => {
            recordUndo();
            const id = card.dataset.playerId;
            if (card.querySelector('input').checked && !starters.has(id) && !bench.includes(id)) placeSelected(id);
            update();
        });
    }
    undoButton.addEventListener('click', () => {
        const previous = history.pop();
        if (!previous) return;
        const chosen = new Set(previous.selected);
        for (const card of cards) card.querySelector('input').checked = chosen.has(card.dataset.playerId);
        starters.clear();
        previous.starters.forEach(id => starters.add(id));
        bench = [...previous.bench];
        captain.value = previous.captain;
        vice.value = previous.vice;
        update();
        guidance.textContent = 'Last lineup change undone. Save your squad to keep this version.';
    });
    for (const id of ['player-search', 'position-filter', 'team-filter'])
        document.getElementById(id).addEventListener(id === 'player-search' ? 'input' : 'change', filter);
    name.addEventListener('input', update);
    form.addEventListener('submit', event => { if (save.disabled) event.preventDefault(); });
    update();
})();
