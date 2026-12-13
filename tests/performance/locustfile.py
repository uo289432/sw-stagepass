from locust import HttpUser, between

from stagepass_workflow import StagePassWorkflow


class StagePassUser(HttpUser):
    tasks = [StagePassWorkflow]
    wait_time = between(0.5, 1.5)
