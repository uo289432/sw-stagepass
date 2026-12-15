from locust import task

from base_workflow import BaseStagePassWorkflow


class VisitorWorkflow(BaseStagePassWorkflow):
    def on_start(self):
        self.auth_headers = {}
        self._init_concerts()

    @task(5)
    def browse_concerts(self):
        self._browse_concerts()

    @task(3)
    def view_concert_detail(self):
        self._view_concert_detail()