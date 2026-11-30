function drawLineGraph(data, canvas) {

    while (data.length < 6) data.push(null);

    const ctx = canvas.getContext('2d');
    const maxValue = 100;
    const padding = 10;
    const width = canvas.width - 2 * padding;
    const height = canvas.height - 2 * padding;

    drawArrow(ctx, canvas, padding);
    drawAxes(ctx, canvas, padding);
    drawGraphLine(ctx, data, canvas, padding, width, height, maxValue);
    drawDataPoints(ctx, data, canvas, padding, width, height, maxValue);
}

function drawArrow(ctx, canvas, padding) {

    const xStart = padding;
    const yStart = canvas.height - padding;
    const xEnd = canvas.width - padding;
    const yEnd = padding;

    ctx.globalAlpha = 1;
    ctx.beginPath();
    ctx.moveTo(xStart, yStart);
    ctx.lineTo(xEnd, yEnd);
    ctx.strokeStyle = '#eee';
    ctx.lineWidth = 8;
    ctx.stroke();

    const arrowSize = 16;
    const angle = Math.atan2(yEnd - yStart, xEnd - xStart);

    ctx.beginPath();
    ctx.moveTo(xEnd, yEnd);
    ctx.lineTo(xEnd - arrowSize * Math.cos(angle - Math.PI / 6), yEnd - arrowSize * Math.sin(angle - Math.PI / 6));
    ctx.lineTo(xEnd - arrowSize * Math.cos(angle + Math.PI / 6), yEnd - arrowSize * Math.sin(angle + Math.PI / 6));
    ctx.fillStyle = '#eee';
    ctx.fill();
    ctx.stroke();
}

function drawAxes(ctx, canvas, padding) {

    ctx.globalAlpha = 0.3;
    ctx.lineWidth = 3;
    ctx.beginPath();
    ctx.moveTo(padding, padding);
    ctx.lineTo(padding, canvas.height - padding);
    ctx.lineTo(canvas.width - padding, canvas.height - padding);
    ctx.strokeStyle = '#666';
    ctx.stroke();
}

function drawGraphLine(ctx, data, canvas, padding, width, height, maxValue) {

    ctx.globalAlpha = 1;
    ctx.lineJoin = 'round';
    ctx.lineWidth = 3;

    ctx.beginPath();
    ctx.moveTo(padding, canvas.height - padding - (data[0] / maxValue) * height);

    for (let i = 1; i < data.length; i++) {

        if (data[i] == null) continue;

        const x = padding + i * (width / (data.length - 1));
        const y = canvas.height - padding - (data[i] / maxValue) * height;
        ctx.strokeStyle = getStrokeColor(data[i]);
        ctx.lineTo(x, y);
        ctx.stroke();
        ctx.beginPath();
        ctx.moveTo(x, y);
    }
}

function drawDataPoints(ctx, data, canvas, padding, width, height, maxValue) {

    for (let i = 0; i < data.length; i++) {

        if (data[i] == null) continue;

        const x = padding + i * (width / (data.length - 1));
        const y = canvas.height - padding - (data[i] / maxValue) * height;
        ctx.beginPath();
        ctx.arc(x, y, 3, 0, Math.PI * 2, false);
        ctx.fillStyle = getFillColor(data[i]);
        ctx.fill();
    }
}

function getStrokeColor(value) {

    if (value < 60) return '#FFB4B4';
    if (value < 80) return '#FFC8AA';
    if (value < 95) return '#B4E6B4';
    return '#F0DC82';
}

function getFillColor(value) {

    if (value < 60) return '#7A0000';
    if (value < 80) return '#A65317';
    if (value < 95) return '#003D00';
    return '#7A6600';
}


async function startPieChartAnimation() {

    const piecharts = document.querySelectorAll('.piechart');

    piecharts.forEach(chart => {

        const canvas = chart.querySelector('.chart');
        const ctx = canvas.getContext('2d');

        // Pie chart data
        const data = [
            parseFloat(canvas.getAttribute('data-measure1-data')),
            parseFloat(canvas.getAttribute('data-measure2-data'))
        ];

        const colors = [
            canvas.getAttribute('data-measure1-color'),
            canvas.getAttribute('data-measure2-color')
        ];

        const total = data.reduce((a, b) => a + b);

        // Center and radius
        const centerX = canvas.width / 2;
        const centerY = canvas.height / 2;
        const radius = Math.min(centerX, centerY) - 2;

        // Animation variables
        let animationProgress = 0; // 0 to 1
        const animationDuration = 1000; // ms
        let startTimestamp = null;

        function drawPieChart(progress) {

            ctx.clearRect(0, 0, canvas.width, canvas.height);

            let startAngle = 0;

            for (let i = 0; i < data.length; i++) {

                const sliceAngle = (data[i] / total) * 2 * Math.PI;
                let endAngle = startAngle + sliceAngle * progress;

                ctx.beginPath();
                ctx.moveTo(centerX, centerY);
                ctx.arc(centerX, centerY, radius, startAngle, endAngle);
                ctx.closePath();
                ctx.fillStyle = colors[i];
                ctx.fill();

                startAngle += sliceAngle * progress;

                if (progress < 1)
                    break; // Only draw the first slice partially during animation
            }
        }

        function animatePieChart(timestamp) {

            if (!startTimestamp) startTimestamp = timestamp;
            const elapsed = timestamp - startTimestamp;
            animationProgress = Math.min(elapsed / animationDuration, 1);

            // Calculate how much of the pie to draw for each slice
            let cumulativeAngle = 0;
            ctx.clearRect(0, 0, canvas.width, canvas.height);

            for (let i = 0; i < data.length; i++) {

                const sliceAngle = (data[i] / total) * 2 * Math.PI;
                let endAngle;

                if (animationProgress * 2 * Math.PI > cumulativeAngle + sliceAngle) {
                    // This slice is fully visible
                    endAngle = cumulativeAngle + sliceAngle;
                } else if (animationProgress * 2 * Math.PI > cumulativeAngle) {
                    // This slice is partially visible
                    endAngle = animationProgress * 2 * Math.PI;
                } else {
                    // This slice is not visible yet
                    break;
                }

                ctx.beginPath();
                ctx.moveTo(centerX, centerY);
                ctx.arc(centerX, centerY, radius, cumulativeAngle, endAngle);
                ctx.closePath();
                ctx.fillStyle = colors[i];
                ctx.fill();

                cumulativeAngle += sliceAngle;
            }

            if (animationProgress < 1) {
                requestAnimationFrame(animatePieChart);
            }
        }

        // Start animation
        requestAnimationFrame(animatePieChart);
    });
}