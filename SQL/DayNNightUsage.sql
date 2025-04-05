-- WITH day_data AS (
--     SELECT AVG(load_power) * 15 AS day_usage
--     FROM (SELECT load_power 
--           FROM realtime_data 
--           WHERE timestamp::TIME BETWEEN '07:00:00' AND '22:00:00' 
--           LIMIT 2016) AS filtered_day_data
-- ),
-- total_data AS (
--     SELECT AVG(load_power) * 24 AS total_usage
--     FROM (SELECT load_power 
--           FROM realtime_data 
--           LIMIT 2016) AS filtered_total_data
-- )
-- SELECT 
--     day_data.day_usage,
--     total_data.total_usage,
--     total_data.total_usage - day_data.day_usage AS night_usage
-- FROM day_data, total_data;

SELECT AVG(load_power)*24 as total_usage
          FROM realtime_data 
          LIMIT 2016